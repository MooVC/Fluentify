namespace Fluentify.Semantics.Shortcut
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    /// <summary>
    /// Finds structs that declare implicit conversions, including closed types used as generic arguments.
    /// </summary>
    internal sealed class ConversionTargets
    {
        private static readonly ConditionalWeakTable<Compilation, ConversionTargets> _cache = new ConditionalWeakTable<Compilation, ConversionTargets>();

        private readonly ConcurrentDictionary<ITypeSymbol, INamedTypeSymbol[]> _compatible = new ConcurrentDictionary<ITypeSymbol, INamedTypeSymbol[]>(SymbolEqualityComparer.Default);
        private readonly Compilation _compilation;
        private readonly ILookup<(string Name, int Arity), GenericNameSyntax> _genericNames;
        private readonly INamedTypeSymbol[] _source;

        private ConversionTargets(Compilation compilation, CancellationToken cancellationToken)
        {
            _compilation = compilation;
            _source = compilation
                .GetSymbolsWithName(_ => true, SymbolFilter.Type, cancellationToken)
                .OfType<INamedTypeSymbol>()
                .Where(type => !type.IsGenericType && DeclaresConversion(type))
                .ToArray();
            _genericNames = compilation.SyntaxTrees
                .SelectMany(tree => tree
                    .GetRoot(cancellationToken)
                    .DescendantNodes()
                    .OfType<GenericNameSyntax>())
                .ToLookup(name => (name.Identifier.ValueText, name.Arity));
        }

        internal static ConversionTargets For(Compilation compilation, CancellationToken cancellationToken)
        {
            return _cache.GetValue(compilation, current => new ConversionTargets(current, cancellationToken));
        }

        internal IEnumerable<INamedTypeSymbol> Find(
            ITypeParameterSymbol parameter,
            ITypeSymbol[] values,
            Func<ITypeSymbol, ITypeSymbol, bool> canRedirect,
            CancellationToken cancellationToken)
        {
            IEnumerable<INamedTypeSymbol> shared = values
                .Select(value => GetCompatibleTargets(value, canRedirect, cancellationToken))
                .Aggregate((left, right) => left.Intersect<INamedTypeSymbol>(right, SymbolEqualityComparer.Default));

            return shared.Concat(GetTypeArguments(parameter, cancellationToken));
        }

        private static bool DeclaresConversion(INamedTypeSymbol type)
        {
            return type.TypeKind == TypeKind.Struct
                && !type.IsRefLikeType
                && !type.GetMembers(WellKnownMemberNames.ImplicitConversionName).IsEmpty;
        }

        private IEnumerable<INamedTypeSymbol> GetCompatibleTargets(
            ITypeSymbol value,
            Func<ITypeSymbol, ITypeSymbol, bool> canRedirect,
            CancellationToken cancellationToken)
        {
            return _compatible.GetOrAdd(value, source => _source
                .Where(candidate =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    return canRedirect(source, candidate);
                })
                .ToArray());
        }

        private IEnumerable<INamedTypeSymbol> GetTypeArguments(ITypeParameterSymbol parameter, CancellationToken cancellationToken)
        {
            INamedTypeSymbol owner = parameter.ContainingType;

            foreach (GenericNameSyntax name in _genericNames[(owner.Name, owner.Arity)])
            {
                SemanticModel model = _compilation.GetSemanticModel(name.SyntaxTree);
                var type = model.GetSymbolInfo(name, cancellationToken).Symbol as INamedTypeSymbol;

                if (!SymbolEqualityComparer.Default.Equals(type?.OriginalDefinition, owner.OriginalDefinition))
                {
                    continue;
                }

                if (type.TypeArguments[parameter.Ordinal] is INamedTypeSymbol target && DeclaresConversion(target))
                {
                    yield return target;
                }
            }
        }
    }
}