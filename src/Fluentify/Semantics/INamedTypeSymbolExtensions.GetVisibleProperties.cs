namespace Fluentify.Semantics
{
    using System.Collections.Generic;
    using System.Linq;
    using Microsoft.CodeAnalysis;

    internal static partial class INamedTypeSymbolExtensions
    {
        internal static IEnumerable<IPropertySymbol> GetVisibleProperties(this INamedTypeSymbol subject)
        {
            return GetDeclaredAndInheritedProperties(subject)
                .Distinct(PropertyNameEqualityComparer.Instance);
        }

        private static IEnumerable<IPropertySymbol> GetDeclaredAndInheritedProperties(INamedTypeSymbol subject)
        {
            for (INamedTypeSymbol type = subject; type != default; type = type.BaseType)
            {
                IEnumerable<IPropertySymbol> properties = type
                    .GetMembers()
                    .OfType<IPropertySymbol>();

                foreach (IPropertySymbol property in properties)
                {
                    yield return property;
                }
            }
        }
    }
}