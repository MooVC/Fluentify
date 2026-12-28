namespace Fluentify.Semantics;

using Fluentify.Model;
using Light.GuardClauses;
using Microsoft.CodeAnalysis;
using static Fluentify.Semantics.INamedTypeSymbolExtensions_Resources;

/// <summary>
/// Provides extensions relating to <see cref="INamedTypeSymbol"/>.
/// </summary>
internal static partial class INamedTypeSymbolExtensions
{
    /// <summary>
    /// Returns a collection of <see cref="Property"/> for each property available within <paramref name="symbol"/>.
    /// </summary>
    /// <param name="symbol">The subject from which the properties are identified.</param>
    /// <param name="compilation">The <see cref="Compilation"/> used to determine if the type associated with a property allows for internal construction.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> that can be used to cancel the operation.</param>
    /// <param name="reportDiagnostic">Receives diagnostics for invalid shortcuts when generating source.</param>
    /// <returns>The collection of <see cref="Property"/> for each property available within <paramref name="symbol"/>.</returns>
    public static IReadOnlyList<Property> GetAllProperties(
        this INamedTypeSymbol symbol,
        Compilation compilation,
        CancellationToken cancellationToken,
        Action<Diagnostic>? reportDiagnostic = default)
    {
        _ = symbol.MustNotBeNull(message: GetAllPropertiesSymbolRequired);
        _ = compilation.MustNotBeNull(message: GetAllPropertiesCompilationRequired);

        var shortcuts = new ShortcutResolver(symbol, compilation, reportDiagnostic, cancellationToken);
        INamedTypeSymbol? current = symbol;
        var mutable = new List<IPropertySymbol>();

        do
        {
            bool isSubject = current.Equals(symbol, SymbolEqualityComparer.Default);
            CollectProperties(current, isSubject, mutable, shortcuts);
            current = current.BaseType;
        }
        while (current is not null && !cancellationToken.IsCancellationRequested);

        return Map(mutable.Distinct(PropertyNameEqualityComparer.Instance), compilation, shortcuts, cancellationToken);
    }

    private static void CollectProperties(
        INamedTypeSymbol type,
        bool isSubject,
        List<IPropertySymbol> mutable,
        ShortcutResolver shortcuts)
    {
        IEnumerable<IPropertySymbol> properties = type
            .GetMembers()
            .OfType<IPropertySymbol>();

        foreach (IPropertySymbol property in properties)
        {
            if (property.IsMutable())
            {
                mutable.Add(property);
            }
            else if (isSubject && !property.IsImplicitlyDeclared && !property.HasIgnore())
            {
                _ = shortcuts.Resolve(property, pattern: default);
            }
        }
    }

    private static IReadOnlyList<Property> Map(
        IEnumerable<IPropertySymbol> symbols,
        Compilation compilation,
        ShortcutResolver shortcuts,
        CancellationToken cancellationToken)
    {
        var mapped = new List<(IPropertySymbol Symbol, Property Property)>();

        foreach (IPropertySymbol symbol in symbols)
        {
            Property property = symbol.Map(compilation, cancellationToken);
            mapped.Add((symbol, property));

            if (!property.IsIgnored && property.Kind.Pattern != Pattern.Scalar)
            {
                shortcuts.Reserve(property.Descriptor);
            }
        }

        foreach ((IPropertySymbol symbol, Property property) in mapped)
        {
            if (!property.IsIgnored)
            {
                property.Shortcuts = shortcuts.Resolve(symbol, property.Kind.Pattern);
            }
        }

        return mapped
            .Select(entry => entry.Property)
            .ToArray();
    }

    private static Property Map(this IPropertySymbol property, Compilation compilation, CancellationToken cancellationToken)
    {
        Kind kind = property.GetKind(compilation, cancellationToken);
        bool isIgnored = property.HasIgnore();
        bool isHidden = !isIgnored && property.HasHide();
        string? descriptor = default;

        if (!isIgnored)
        {
            descriptor = property.GetDescriptor();
        }

        descriptor ??= property.GetDefaultDescriptor();

        return new Property
        {
            Accessibility = property.DeclaredAccessibility,
            Descriptor = descriptor,
            IsHidden = isHidden,
            IsIgnored = isIgnored,
            Kind = kind,
            Name = property.Name,
            ThrowsWhenValueIsNull = property.ThrowsWhenValueIsNull(),
        };
    }
}