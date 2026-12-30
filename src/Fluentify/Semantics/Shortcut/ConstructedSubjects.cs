namespace Fluentify.Semantics.Shortcut
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    /// <summary>
    /// Finds the type arguments used together on a subject, including receivers whose type is inferred.
    /// </summary>
    internal sealed class ConstructedSubjects
    {
        private readonly Compilation _compilation;
        private readonly ILookup<string, SimpleNameSyntax> _names;
        private readonly ConcurrentDictionary<(string Name, int ParameterCount), INamedTypeSymbol[]> _receivers = new ConcurrentDictionary<(string, int), INamedTypeSymbol[]>();

        internal ConstructedSubjects(Compilation compilation, CancellationToken cancellationToken)
        {
            _compilation = compilation;

            _names = compilation.SyntaxTrees
                .SelectMany(tree => tree
                    .GetRoot(cancellationToken)
                    .DescendantNodes()
                    .OfType<SimpleNameSyntax>())
                .Where(name => name is GenericNameSyntax || GetReceiver(name) != default)
                .ToLookup(name => name.Identifier.ValueText, StringComparer.Ordinal);
        }

        internal IEnumerable<INamedTypeSymbol> Find(INamedTypeSymbol owner, (string Name, int ParameterCount) shortcut, CancellationToken cancellationToken)
        {
            return GetExplicitTypes(owner, cancellationToken)
                .Concat(GetReceivers(shortcut, cancellationToken))
                .Where(type => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, owner.OriginalDefinition))
                .Where(type => !type.IsUnboundGenericType && type.TypeKind != TypeKind.Error)
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        }

        private static IEnumerable<INamedTypeSymbol> GetHierarchy(INamedTypeSymbol receiver)
        {
            for (INamedTypeSymbol type = receiver; type != default; type = type.BaseType)
            {
                yield return type;
            }
        }

        private static ExpressionSyntax GetReceiver(SimpleNameSyntax name)
        {
            if (name.Parent is MemberAccessExpressionSyntax access && access.Name == name)
            {
                return access.Expression;
            }

            return name.Parent is MemberBindingExpressionSyntax binding
                ? binding.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>()?.Expression
                : default;
        }

        private static bool CanIdentifySubject(SimpleNameSyntax name, int parameterCount)
        {
            return !(name.Parent?.Parent is InvocationExpressionSyntax invocation)
                || !(invocation.Parent is ExpressionStatementSyntax)
                || invocation.ArgumentList.Arguments.Count == parameterCount;
        }

        private IEnumerable<INamedTypeSymbol> GetExplicitTypes(INamedTypeSymbol owner, CancellationToken cancellationToken)
        {
            return _names[owner.Name]
                .OfType<GenericNameSyntax>()
                .Where(name => name.Arity == owner.Arity)
                .Select(name => _compilation
                    .GetSemanticModel(name.SyntaxTree)
                    .GetSymbolInfo(name, cancellationToken)
                    .Symbol)
                .OfType<INamedTypeSymbol>();
        }

        private IEnumerable<INamedTypeSymbol> GetReceiverTypes(
            IGrouping<SyntaxTree, ExpressionSyntax> receivers,
            CancellationToken cancellationToken)
        {
            SemanticModel model = _compilation.GetSemanticModel(receivers.Key);

            return receivers
                .Select(receiver => model.GetTypeInfo(receiver, cancellationToken).Type)
                .OfType<INamedTypeSymbol>();
        }

        private IEnumerable<INamedTypeSymbol> GetReceivers((string Name, int ParameterCount) shortcut, CancellationToken cancellationToken)
        {
            return _receivers.GetOrAdd(shortcut, key => _names[key.Name]
                .Where(name => CanIdentifySubject(name, key.ParameterCount))
                .Select(GetReceiver)
                .Where(receiver => receiver != default)
                .GroupBy(receiver => receiver.SyntaxTree)
                .SelectMany(group => GetReceiverTypes(group, cancellationToken))
                .SelectMany(GetHierarchy)
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
                .ToArray());
        }
    }
}