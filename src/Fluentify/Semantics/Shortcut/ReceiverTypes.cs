namespace Fluentify.Semantics.Shortcut
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    /// <summary>
    /// Finds the bound source of a fluent call before its generated extensions are available.
    /// </summary>
    internal sealed class ReceiverTypes
    {
        private readonly CancellationToken _cancellationToken;
        private readonly string _extensions;
        private readonly SemanticModel _model;
        private readonly HashSet<ExpressionSyntax> _visited = new HashSet<ExpressionSyntax>();

        internal ReceiverTypes(SemanticModel model, string extensions, CancellationToken cancellationToken)
        {
            _model = model;
            _extensions = extensions;
            _cancellationToken = cancellationToken;
        }

        internal IEnumerable<INamedTypeSymbol> Find(IEnumerable<SimpleNameSyntax> calls)
        {
            var pending = new Stack<ExpressionSyntax>(calls
                .Select(GetReceiver)
                .Where(receiver => receiver != default));

            while (pending.Count > 0)
            {
                ExpressionSyntax expression = pending.Pop();

                if (!_visited.Add(expression))
                {
                    continue;
                }

                ITypeSymbol type = _model.GetTypeInfo(expression, _cancellationToken).Type;

                if (type == default || type.TypeKind == TypeKind.Error)
                {
                    AddOrigins(expression, pending);
                }
                else if (type is INamedTypeSymbol named)
                {
                    yield return named;
                }
            }
        }

        private static ExpressionSyntax GetStaticSubject(InvocationExpressionSyntax invocation)
        {
            SeparatedSyntaxList<ArgumentSyntax> arguments = invocation.ArgumentList.Arguments;

            return arguments.FirstOrDefault(argument => argument.NameColon?.Name.Identifier.ValueText == "subject")?.Expression
                ?? arguments.FirstOrDefault()?.Expression;
        }

        private ExpressionSyntax GetReceiver(SimpleNameSyntax name)
        {
            if (name.Parent is InvocationExpressionSyntax invocation)
            {
                return GetStaticSubject(invocation);
            }

            if (name.Parent is MemberAccessExpressionSyntax access)
            {
                return IsStaticInvocation(access) ? GetStaticSubject((InvocationExpressionSyntax)access.Parent) : access.Expression;
            }

            return name.Parent is MemberBindingExpressionSyntax binding
                ? binding.Ancestors()
                    .OfType<ConditionalAccessExpressionSyntax>()
                    .FirstOrDefault(conditional => conditional.WhenNotNull.Span.Contains(binding.Span))?.Expression
                : default;
        }

        private bool IsStaticInvocation(MemberAccessExpressionSyntax access)
        {
            if (!(access.Parent is InvocationExpressionSyntax))
            {
                return false;
            }

            var qualifier = access.Expression as MemberAccessExpressionSyntax;
            SimpleNameSyntax name = qualifier?.Name ?? access.Expression as SimpleNameSyntax;

            return name?.Identifier.ValueText == _extensions;
        }

        private void AddOrigins(ExpressionSyntax expression, Stack<ExpressionSyntax> pending)
        {
            if (expression is IdentifierNameSyntax identifier)
            {
                AddLocalInitializer(identifier, pending);
            }
            else if (expression is InvocationExpressionSyntax invocation)
            {
                AddInvocationReceiver(invocation, pending);
            }
            else
            {
                foreach (ExpressionSyntax child in expression.ChildNodes().OfType<ExpressionSyntax>())
                {
                    pending.Push(child);
                }
            }
        }

        private void AddInvocationReceiver(InvocationExpressionSyntax invocation, Stack<ExpressionSyntax> pending)
        {
            SimpleNameSyntax name = invocation.Expression as SimpleNameSyntax
                ?? (invocation.Expression as MemberAccessExpressionSyntax)?.Name
                ?? (invocation.Expression as MemberBindingExpressionSyntax)?.Name;

            if (name != default && GetReceiver(name) is ExpressionSyntax receiver)
            {
                pending.Push(receiver);
            }
        }

        private void AddLocalInitializer(IdentifierNameSyntax identifier, Stack<ExpressionSyntax> pending)
        {
            var local = _model.GetSymbolInfo(identifier, _cancellationToken).Symbol as ILocalSymbol;
            SyntaxReference reference = local?.DeclaringSyntaxReferences.FirstOrDefault();

            var variable = reference?.GetSyntax(_cancellationToken) as VariableDeclaratorSyntax;

            if (variable?.Initializer != default)
            {
                pending.Push(variable.Initializer.Value);
            }
        }
    }
}