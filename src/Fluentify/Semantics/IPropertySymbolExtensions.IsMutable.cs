namespace Fluentify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Fluentify.Semantics.IPropertySymbolExtensions_Resources;

    internal static partial class IPropertySymbolExtensions
    {
        /// <summary>
        /// Checks whether or not the specified <paramref name="property"/> is deemed mutable in the context of an Internal extension method.
        /// </summary>
        /// <param name="property">The property to check.</param>
        /// <returns>True if the property is deemed mutable, otherwise False.</returns>
        public static bool IsMutable(this IPropertySymbol property)
        {
            _ = property.MustNotBeNull(message: IsMutablePropertyRequired);

            return !property.IsIndexer
                && !property.IsStatic
                && !property.IsImplicitlyDeclared
                && IsAccessible(property.DeclaredAccessibility)
                && property.SetMethod is IMethodSymbol setter
                && IsAccessible(setter.DeclaredAccessibility)
                && property.ExplicitInterfaceImplementations.IsDefaultOrEmpty;
        }

        private static bool IsAccessible(Accessibility accessibility)
        {
            return accessibility == Accessibility.Public || accessibility == Accessibility.Internal;
        }
    }
}