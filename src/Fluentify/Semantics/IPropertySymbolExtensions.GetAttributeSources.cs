namespace Fluentify.Semantics
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    internal static partial class IPropertySymbolExtensions
    {
        internal static IEnumerable<ISymbol> GetAttributeSources(
            this IPropertySymbol property,
            INamedTypeSymbol subject,
            CancellationToken cancellationToken)
        {
            foreach (INamedTypeSymbol type in GetDeclaringTypes(subject, property.ContainingType))
            {
                if (SymbolEqualityComparer.Default.Equals(type, property.ContainingType))
                {
                    yield return property;
                }

                foreach (IParameterSymbol parameter in GetPositionalParameters(type, property, cancellationToken))
                {
                    yield return parameter;
                }
            }
        }

        private static IEnumerable<INamedTypeSymbol> GetDeclaringTypes(INamedTypeSymbol subject, INamedTypeSymbol owner)
        {
            for (INamedTypeSymbol type = subject; type?.IsRecord == true; type = type.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(type, owner))
                {
                    break;
                }

                yield return type;
            }

            yield return owner;
        }

        private static IEnumerable<IParameterSymbol> GetPositionalParameters(
            INamedTypeSymbol type,
            IPropertySymbol property,
            CancellationToken cancellationToken)
        {
            if (!type.IsRecord)
            {
                return Array.Empty<IParameterSymbol>();
            }

            return type.InstanceConstructors
                .SelectMany(constructor => constructor.Parameters)
                .Where(parameter => parameter.Name == property.Name && !parameter.GetAttributes().IsEmpty)
                .Where(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type))
                .Where(parameter => parameter.DeclaringSyntaxReferences.IsEmpty || parameter.DeclaringSyntaxReferences.Any(reference =>
                    (reference.GetSyntax(cancellationToken) as ParameterSyntax)?.Parent?.Parent is RecordDeclarationSyntax));
        }
    }
}