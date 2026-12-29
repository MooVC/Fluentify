namespace Fluentify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Fluentify.IgnoreAttributeGenerator;
    using static Fluentify.Semantics.ISymbolExtensions_Resources;

    internal static partial class ISymbolExtensions
    {
        /// <summary>
        /// Determines whether or not the <paramref name="symbol"/> provided is annotated with the Ignore attribute.
        /// </summary>
        /// <param name="symbol">The symbol for the record to be checked for the presence of the Ignore attribute.</param>
        /// <returns>True if the Ignore attribute is present on the <paramref name="symbol"/>, otherwise False.</returns>
        public static bool HasIgnore(this ISymbol symbol)
        {
            _ = symbol.MustNotBeNull(message: HasIgnoreSymbolRequired);

            return symbol.HasAttribute(Name);
        }
    }
}