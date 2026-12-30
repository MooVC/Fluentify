namespace Fluentify.Semantics
{
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using static Fluentify.Semantics.INamedTypeSymbolExtensions_Resources;

    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Returns a collection of <see cref="Generic"/> for each type parameter identified for <paramref name="symbol"/>.
        /// </summary>
        /// <param name="symbol">The subject from which the type parameters are identified.</param>
        /// <returns>The collection of <see cref="Generic"/> for each type parameter identified for <paramref name="symbol"/>.</returns>
        public static IReadOnlyList<Generic> GetGenerics(this INamedTypeSymbol symbol)
        {
            _ = symbol.MustNotBeNull(message: GetGenericsSymbolRequired);

            return symbol
                .TypeParameters
                .Select(parameter => new Generic
                {
                    Constraints = parameter.GetConstraints(),
                    Name = SyntaxFacts.GetKeywordKind(parameter.Name) == SyntaxKind.None ? parameter.Name : $"@{parameter.Name}",
                })
                .ToArray();
        }
    }
}