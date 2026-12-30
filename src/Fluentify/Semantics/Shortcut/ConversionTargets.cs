namespace Fluentify.Semantics.Shortcut
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using Microsoft.CodeAnalysis;

    /// <summary>
    /// Finds structs that declare implicit conversions, including closed types used as generic arguments.
    /// </summary>
    internal sealed class ConversionTargets
    {
        private static readonly ConditionalWeakTable<Compilation, ConversionTargets> _cache = new ConditionalWeakTable<Compilation, ConversionTargets>();

        private readonly ConcurrentDictionary<ITypeSymbol, INamedTypeSymbol[]> _compatible = new ConcurrentDictionary<ITypeSymbol, INamedTypeSymbol[]>(SymbolEqualityComparer.Default);
        private readonly INamedTypeSymbol[] _source;
        private readonly ConstructedSubjects _subjects;

        private ConversionTargets(Compilation compilation, CancellationToken cancellationToken)
        {
            _source = compilation
                .GetSymbolsWithName(_ => true, SymbolFilter.Type, cancellationToken)
                .OfType<INamedTypeSymbol>()
                .Where(type => !type.IsGenericType && DeclaresConversion(type))
                .ToArray();
            _subjects = new ConstructedSubjects(compilation, cancellationToken);
        }

        internal static ConversionTargets For(Compilation compilation, CancellationToken cancellationToken)
        {
            return _cache.GetValue(compilation, current => new ConversionTargets(current, cancellationToken));
        }

        internal IEnumerable<INamedTypeSymbol> FindCommon(
            ITypeSymbol[] values,
            Func<ITypeSymbol, ITypeSymbol, bool> canRedirect,
            CancellationToken cancellationToken)
        {
            return values
                .Select(value => GetCompatibleTargets(value, canRedirect, cancellationToken))
                .Aggregate((left, right) => left.Intersect<INamedTypeSymbol>(right, SymbolEqualityComparer.Default));
        }

        internal IEnumerable<INamedTypeSymbol> FindSubjects(INamedTypeSymbol owner, (string Name, int ParameterCount) shortcut, CancellationToken cancellationToken)
        {
            return _subjects.Find(owner, shortcut, cancellationToken);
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
    }
}