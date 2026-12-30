namespace Fluentify.Semantics
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Fluentify.Semantics.Shortcut;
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
        /// <param name="reportInvalidCollectionDescriptor">Receives the location, property name and reason for an invalid collection descriptor during analysis.</param>
        /// <returns>The collection of <see cref="Property"/> for each property available within <paramref name="symbol"/>.</returns>
        public static IReadOnlyList<Property> GetAllProperties(
            this INamedTypeSymbol symbol,
            Compilation compilation,
            CancellationToken cancellationToken,
            Action<Diagnostic> reportDiagnostic = default,
            Action<Location, string, string> reportInvalidCollectionDescriptor = default)
        {
            _ = symbol.MustNotBeNull(message: GetAllPropertiesSymbolRequired);
            _ = compilation.MustNotBeNull(message: GetAllPropertiesCompilationRequired);

            var shortcuts = new Resolver(symbol, compilation, reportDiagnostic, cancellationToken, reportInvalidCollectionDescriptor);
            INamedTypeSymbol current = symbol;
            var mutable = new List<IPropertySymbol>();

            do
            {
                CollectProperties(current, symbol, mutable, shortcuts, cancellationToken);
                current = current.BaseType;
            }
            while (current != default && !cancellationToken.IsCancellationRequested);

            return Map(symbol, mutable.Distinct(PropertyNameEqualityComparer.Instance), compilation, shortcuts, cancellationToken);
        }

        private static void CollectProperties(
            INamedTypeSymbol type,
            INamedTypeSymbol subject,
            List<IPropertySymbol> mutable,
            Resolver shortcuts,
            CancellationToken cancellationToken)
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
                else if (IsDeclaredOnSubject(property, subject, cancellationToken))
                {
                    shortcuts.ReportUnsupportedProperty(property);
                }
            }
        }

        private static bool IsDeclaredOnSubject(IPropertySymbol property, INamedTypeSymbol subject, CancellationToken cancellationToken)
        {
            if (property.IsImplicitlyDeclared || property.HasIgnore())
            {
                return false;
            }

            return property
                .GetAttributeSources(subject, cancellationToken)
                .Any(source => SymbolEqualityComparer.Default.Equals(source.ContainingType, subject) && !source.HasIgnore());
        }

        private static IReadOnlyList<Property> Map(
            INamedTypeSymbol subject,
            IEnumerable<IPropertySymbol> symbols,
            Compilation compilation,
            Resolver shortcuts,
            CancellationToken cancellationToken)
        {
            (IPropertySymbol Symbol, Property Property)[] mapped = symbols
                .Select(symbol => (Symbol: symbol, Property: symbol.ToProperty(compilation, cancellationToken, subject)))
                .ToArray();

            shortcuts.Resolve(mapped);

            return mapped
                .Select(entry => entry.Property)
                .ToArray();
        }
    }
}