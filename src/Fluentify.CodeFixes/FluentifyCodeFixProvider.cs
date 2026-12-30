namespace Fluentify.CodeFixes;

using System.Collections.Immutable;
using System.Composition;
using Light.GuardClauses;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using static Fluentify.CodeFixes.FluentifyCodeFixProvider_Resources;

/// <summary>
/// Offers C# code actions for Fluentify diagnostics in Roslyn workspaces.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(FluentifyCodeFixProvider))]
[Shared]
public sealed class FluentifyCodeFixProvider : CodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
    [
        "FLTFY02", "FLTFY03", "FLTFY04", "FLTFY05", "FLTFY06", "FLTFY07", "FLTFY08", "FLTFY09",
        "FLTFY10", "FLTFY11", "FLTFY12", "FLTFY14", "FLTFY15", "FLTFY16", "FLTFY17",
    ];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider()
    {
        return VerifiedFixAllProvider.Instance;
    }

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        _ = context.MustNotBeDefault(message: RegisterCodeFixesContextRequired);

        SyntaxNode? root = await context.Document
            .GetSyntaxRootAsync(context.CancellationToken)
            .ConfigureAwait(false);

        if (root == default)
        {
            return;
        }

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            if (FixableDiagnosticIds.Contains(diagnostic.Id))
            {
                await RegisterVerifiedActionsAsync(context, root, diagnostic)
                    .ConfigureAwait(false);
            }
        }
    }

    private static async Task RegisterVerifiedActionsAsync(CodeFixContext context, SyntaxNode root, Diagnostic diagnostic)
    {
        var proposals = new List<CodeAction>();
        var candidate = new CodeFixContext(context.Document, diagnostic, (action, _) => proposals.Add(action), context.CancellationToken);

        await RegisterAsync(candidate, root, diagnostic)
            .ConfigureAwait(false);

        foreach (CodeAction proposal in proposals)
        {
            bool safe = await CodeFixSafety
                .IsSafeAsync(context.Document.Project.Solution, proposal, context.CancellationToken)
                .ConfigureAwait(false);

            if (safe)
            {
                context.RegisterCodeFix(proposal, diagnostic);
            }
        }
    }

    private static Task RegisterAsync(CodeFixContext context, SyntaxNode root, Diagnostic diagnostic)
    {
        switch (diagnostic.Id)
        {
            case "FLTFY08":

                TypeDeclarationFix.RegisterPartialRecord(context, root, diagnostic);

                return Task.CompletedTask;

            case "FLTFY17":

                return IgnoredReturnValueFix.RegisterAsync(context, root, diagnostic);

            default:

                return AttributeFix.RegisterAsync(context, root, diagnostic);
        }
    }
}