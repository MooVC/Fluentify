namespace Fluentify.CodeFixes;

using Light.GuardClauses;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using static Fluentify.CodeFixes.VerifiedFixAllProvider_Resources;

internal sealed class VerifiedFixAllProvider : FixAllProvider
{
    internal static readonly VerifiedFixAllProvider Instance = new();

    private VerifiedFixAllProvider()
    {
    }

    public override async Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
    {
        _ = fixAllContext.MustNotBeNull(message: GetFixContextRequired);

        CodeAction? batch = await WellKnownFixAllProviders.BatchFixer
            .GetFixAsync(fixAllContext)
            .ConfigureAwait(false);

        if (batch == default)
        {
            return default;
        }

        bool safe = await CodeFixSafety
            .IsSafeAsync(fixAllContext.Solution, batch, fixAllContext.CancellationToken)
            .ConfigureAwait(false);

        return safe ? batch : default;
    }
}