namespace Fluentify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Fluentify.HideAttributeGenerator;
    using static Fluentify.Semantics.ISymbolExtensions_Resources;

    internal static partial class ISymbolExtensions
    {
        /// <summary>
        /// Determines whether or not the <paramref name="symbol"/> provided is annotated with the Hide attribute.
        /// </summary>
        /// <param name="symbol">The symbol for the record to be checked for the presence of the Hide attribute.</param>
        /// <returns>True if the Hide attribute is present on the <paramref name="symbol"/>, otherwise False.</returns>
        public static bool HasHide(this ISymbol symbol)
        {
            _ = symbol.MustNotBeNull(message: HasHideSymbolRequired);

            return symbol.HasAttribute(Name);
        }
    }
}