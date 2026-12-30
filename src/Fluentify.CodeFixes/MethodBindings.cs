namespace Fluentify.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class MethodBindings
{
    internal static async Task<bool> ArePreservedAsync(Document original, Document updated, CancellationToken cancellationToken)
    {
        SemanticModel? before = await original
            .GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(false);
        SemanticModel? after = await updated
            .GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(false);

        return before != default && after != default && ArePreserved(before, after, cancellationToken);
    }

    private static bool ArePreserved(SemanticModel before, SemanticModel after, CancellationToken cancellationToken)
    {
        using IEnumerator<SyntaxNode> candidates = GetReferences(after, cancellationToken)
            .GetEnumerator();

        foreach (SyntaxNode reference in GetReferences(before, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!candidates.MoveNext() || !Matches(before, reference, after, candidates.Current, cancellationToken))
            {
                return false;
            }
        }

        return !candidates.MoveNext();
    }

    private static IEnumerable<SyntaxNode> GetReferences(SemanticModel model, CancellationToken cancellationToken)
    {
        return model.SyntaxTree
            .GetRoot(cancellationToken)
            .DescendantNodes(node => node is not AttributeListSyntax)
            .Where(IsMethodReference);
    }

    private static bool IsMethodReference(SyntaxNode node)
    {
        return node switch
        {
            BaseObjectCreationExpressionSyntax or ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax => true,
            SimpleNameSyntax name when name.Parent is AssignmentExpressionSyntax assignment => assignment.Left != name,
            SimpleNameSyntax name => !SyntaxFacts.IsInNamespaceOrTypeContext(name),
            _ => false,
        };
    }

    private static bool Matches(SemanticModel before, SyntaxNode original, SemanticModel after, SyntaxNode updated, CancellationToken cancellationToken)
    {
        if (before.GetSymbolInfo(original, cancellationToken).Symbol is not IMethodSymbol target)
        {
            return true;
        }

        if (after.GetSymbolInfo(updated, cancellationToken).Symbol is not IMethodSymbol candidate)
        {
            return false;
        }

        return Equals(target.ContainingAssembly?.Identity, candidate.ContainingAssembly?.Identity)
            && (target.ReducedFrom ?? target).GetDocumentationCommentId() == (candidate.ReducedFrom ?? candidate).GetDocumentationCommentId()
            && target.ToDisplayString() == candidate.ToDisplayString();
    }
}