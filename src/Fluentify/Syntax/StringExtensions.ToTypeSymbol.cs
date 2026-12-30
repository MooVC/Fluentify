namespace Fluentify.Syntax
{
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Fluentify.Syntax.StringExtensions_Resources;

    internal static partial class StringExtensions
    {
        public static Symbol ToTypeSymbol(this string spelling)
        {
            _ = spelling.MustNotBeNull(message: ToTypeSymbolSpellingRequired);

            var exactTypeName = (Moniker)spelling;

            return (Qualification)exactTypeName;
        }
    }
}