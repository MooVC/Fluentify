namespace Fluentify.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using static Fluentify.CodeFixes.IgnoredReturnValueFix_Resources;

internal static class IgnoredReturnValueFix
{
    internal static async Task RegisterAsync(CodeFixContext context, SyntaxNode root, Diagnostic diagnostic)
    {
        InvocationExpressionSyntax? invocation = root
            .FindToken(diagnostic.Location.SourceSpan.Start)
            .Parent
            ?.FirstAncestorOrSelf<InvocationExpressionSyntax>();

        CancellationToken cancellationToken = context.CancellationToken;

        SemanticModel? model = await context.Document
            .GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(false);

        if (invocation == default || model?.GetOperation(invocation, cancellationToken) is not IInvocationOperation operation)
        {
            return;
        }

        ExpressionSyntax? expression = GetIgnoredExpression(operation);

        if (expression == default || IsExpressionTree(expression, model, cancellationToken))
        {
            return;
        }

        IdentifierNameSyntax? receiver = GetWritableReceiver(expression, model, cancellationToken);

        if (receiver != default)
        {
            string title = string.Format(AssignResultTitle, receiver.Identifier.Text);

            RegisterAssignment(receiver.WithoutTrivia(), title, "AssignFluentResult");
        }

        if (CanDiscard(expression, model))
        {
            RegisterAssignment(SyntaxFactory.IdentifierName("_"), DiscardResultTitle, "DiscardFluentResult");
        }

        void RegisterAssignment(IdentifierNameSyntax target, string title, string equivalenceKey)
        {
            var action = CodeAction.Create(
                title,
                _ => Task.FromResult(AssignResult(context.Document, root, expression, target)),
                equivalenceKey);

            context.RegisterCodeFix(action, diagnostic);
        }
    }

    private static Document AssignResult(Document document, SyntaxNode root, ExpressionSyntax expression, IdentifierNameSyntax target)
    {
        SyntaxToken equals = SyntaxFactory
            .Token(SyntaxKind.EqualsToken)
            .WithLeadingTrivia(SyntaxFactory.Space)
            .WithTrailingTrivia(SyntaxFactory.Space);

        AssignmentExpressionSyntax assignment = SyntaxFactory
            .AssignmentExpression(SyntaxKind.SimpleAssignmentExpression, target, equals, expression.WithoutTrivia())
            .WithTriviaFrom(expression);

        SyntaxNode updated = root.ReplaceNode(expression, assignment);

        return document.WithSyntaxRoot(updated);
    }

    private static bool CanAssign(ILocalSymbol local)
    {
        return !local.IsConst && !local.IsFixed && !local.IsForEach && !local.IsUsing && local.RefKind is RefKind.None or RefKind.Ref;
    }

    private static bool CanDiscard(ExpressionSyntax expression, SemanticModel model)
    {
        return expression.SyntaxTree.Options is CSharpParseOptions { LanguageVersion: >= LanguageVersion.CSharp7 }
            && model.LookupSymbols(expression.SpanStart, name: "_").IsEmpty;
    }

    private static ExpressionSyntax? GetIgnoredExpression(IOperation operation)
    {
        while (operation.Parent is IConditionalAccessOperation conditional && conditional.WhenNotNull == operation)
        {
            operation = conditional;
        }

        return operation.Parent is IExpressionStatementOperation ? operation.Syntax as ExpressionSyntax : default;
    }

    private static IdentifierNameSyntax? GetWritableReceiver(ExpressionSyntax expression, SemanticModel model, CancellationToken cancellationToken)
    {
        ExpressionSyntax receiver = expression;

        while (receiver is InvocationExpressionSyntax invocation)
        {
            if (invocation.Expression is not MemberAccessExpressionSyntax access || !IsFluentUpdate(invocation, model, cancellationToken))
            {
                return default;
            }

            receiver = access.Expression;
        }

        if (receiver is not IdentifierNameSyntax identifier)
        {
            return default;
        }

        ISymbol? symbol = model.GetSymbolInfo(identifier, cancellationToken).Symbol;
        ITypeSymbol? writableType = GetWritableType(symbol);
        bool canAssign = writableType != default && model.ClassifyConversion(expression, writableType).IsIdentity;

        return canAssign ? identifier : default;
    }

    private static ITypeSymbol? GetWritableType(ISymbol? symbol)
    {
        return symbol switch
        {
            ILocalSymbol local when CanAssign(local) => local.Type,
            IParameterSymbol { RefKind: RefKind.None or RefKind.Ref or RefKind.Out } parameter => parameter.Type,
            _ => default,
        };
    }

    private static bool IsExpressionTree(ExpressionSyntax expression, SemanticModel model, CancellationToken cancellationToken)
    {
        return expression.Parent is LambdaExpressionSyntax lambda
            && model.GetTypeInfo(lambda, cancellationToken).ConvertedType is INamedTypeSymbol type
            && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, model.Compilation.GetTypeByMetadataName("System.Linq.Expressions.Expression`1"));
    }

    private static bool IsFluentUpdate(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken cancellationToken)
    {
        if (model.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol { ReducedFrom: IMethodSymbol method })
        {
            return false;
        }

        INamedTypeSymbol? marker = method.ContainingAssembly.GetTypeByMetadataName("Fluentify.Internal.FluentUpdateAttribute");

        return marker != default && method
            .GetAttributes()
            .Any(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, marker));
    }
}