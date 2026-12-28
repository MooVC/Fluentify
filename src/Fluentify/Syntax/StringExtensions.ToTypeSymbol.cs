namespace Fluentify.Syntax;

using Light.GuardClauses;
using MooVC.Syntax;
using MooVC.Syntax.CSharp;
using static Fluentify.Syntax.StringExtensions_Resources;

internal static partial class StringExtensions
{
    public static Symbol ToTypeSymbol(this string spelling)
    {
        _ = spelling.MustNotBeNull(message: ToTypeSymbolSpellingRequired);

        // Keep compound Roslyn type spellings intact when passing them to the builder.
        if (spelling.EndsWith("Attribute", StringComparison.Ordinal))
        {
            // Qualification otherwise treats the suffix as an attribute usage.
            spelling += "/**/";
        }

        return (Qualification)(Moniker)spelling;
    }
}