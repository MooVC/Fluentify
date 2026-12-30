namespace Fluentify.Semantics
{
    using System;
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
            var hidden = new HashSet<string>(StringComparer.Ordinal);

            for (INamedTypeSymbol type = subject; type != default; type = type.BaseType)
            {
                IEnumerable<ISymbol> members = type
                    .GetMembers()
                    .Where(member => IsAccessibleFromExtensions(member, subject.ContainingAssembly))
                    .Where(member => !hidden.Contains(member.Name));

                foreach (ISymbol member in members)
                {
                    if (member is IPropertySymbol property)
                    {
                        yield return property;
                    }
                    else if (CanHideProperty(member))
                    {
                        _ = hidden.Add(member.Name);
                    }
                }
            }
        }

        private static bool CanHideProperty(ISymbol member)
        {
            return member.CanBeReferencedByName && (!(member is INamedTypeSymbol nested) || nested.Arity == 0);
        }

        private static bool IsAccessibleFromExtensions(ISymbol member, IAssemblySymbol assembly)
        {
            if (member.DeclaredAccessibility == Accessibility.Public)
            {
                return true;
            }

            bool allowsInternalAccess = member.DeclaredAccessibility == Accessibility.Internal
                || member.DeclaredAccessibility == Accessibility.ProtectedOrInternal;

            return allowsInternalAccess
                && (SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, assembly) || member.ContainingAssembly.GivesAccessTo(assembly));
        }
    }
}