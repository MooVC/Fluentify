namespace Fluentify.Semantics
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Fluentify.Semantics.Shortcut;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Fluentify.Semantics.INamedTypeSymbolExtensions_Resources;

    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Returns a collection of <see cref="Property"/> for each property explicitly declared within <paramref name="symbol"/>.
        /// </summary>
        /// <param name="symbol">The subject from which the properties are identified.</param>
        /// <param name="compilation">The <see cref="Compilation"/> used to determine if the type associated with a property allows for internal construction.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> that can be used to cancel the operation.</param>
        /// <returns>The collection of <see cref="Property"/> for each property explicitly declared within <paramref name="symbol"/>.</returns>
        public static IReadOnlyList<Property> GetProperties(this INamedTypeSymbol symbol, Compilation compilation, CancellationToken cancellationToken)
        {
            _ = symbol.MustNotBeNull(message: GetPropertiesSymbolRequired);
            _ = compilation.MustNotBeNull(message: GetPropertiesCompilationRequired);

            var shortcuts = new Resolver(symbol, compilation, reportDiagnostic: default, cancellationToken);

            IEnumerable<IPropertySymbol> mutable = symbol
                .GetMembers()
                .OfType<IPropertySymbol>()
                .Where(property => property.IsMutable());

            return Map(symbol, mutable, compilation, shortcuts, cancellationToken);
        }
    }
}