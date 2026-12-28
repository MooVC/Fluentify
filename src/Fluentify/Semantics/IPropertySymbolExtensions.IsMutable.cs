namespace Fluentify.Semantics;

using System.Collections.Immutable;
using Light.GuardClauses;
using Microsoft.CodeAnalysis;

/// <summary>
/// Provides extensions relating to <see cref="IPropertySymbol"/>.
/// </summary>
internal static partial class IPropertySymbolExtensions
{
    /// <summary>
    /// Checks whether or not the specified <paramref name="property"/> is deemed mutable in the context of an Internal extension method.
    /// </summary>
    /// <param name="property">The property to check.</param>
    /// <returns>True if the property is deemed mutable, otherwise False.</returns>
    public static bool IsMutable(this IPropertySymbol property)
    {
        _ = property.MustNotBeNull(message: IPropertySymbolExtensions_IsMutable_Resources.IsMutablePropertyRequired);

        static bool IsAccessible(Accessibility accessibility)
        {
            return accessibility == Accessibility.Public || accessibility == Accessibility.Internal;
        }

        static bool IsInitializable(IPropertySymbol property)
        {
            return property.SetMethod is not null && IsAccessible(property.SetMethod.DeclaredAccessibility);
        }

        static bool IsExplicitlyDeclaredInstanceProperty(IPropertySymbol property)
        {
            return !(property.IsStatic || property.IsImplicitlyDeclared);
        }

        static bool IsIndexless(IPropertySymbol property)
        {
            return !property.IsIndexer;
        }

        static bool HasNoExplicitInterfaceImplementations(IPropertySymbol property)
        {
            return property.ExplicitInterfaceImplementations.IsDefaultOrEmpty;
        }

        return IsIndexless(property)
            && IsExplicitlyDeclaredInstanceProperty(property)
            && IsAccessible(property.DeclaredAccessibility)
            && IsInitializable(property)
            && HasNoExplicitInterfaceImplementations(property);
    }
}