namespace Fluentify.Semantics
{
    using System;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Fluentify.Semantics.IPropertySymbolExtensions_Resources;
    using static Fluentify.SkipAutoInitializationAttributeGenerator;
    using Type = Fluentify.Model.Type;

    internal static partial class IPropertySymbolExtensions
    {
        private const string Collection = "global::System.Collections.Generic.ICollection<T>";
        private const string Enumerable = "global::System.Collections.Generic.IEnumerable<T>";
        private const string ListInterface = "global::System.Collections.Generic.IList<T>";
        private const string ReadOnlyCollection = "global::System.Collections.Generic.IReadOnlyCollection<T>";
        private const string ReadOnlyList = "global::System.Collections.Generic.IReadOnlyList<T>";
        private const string ImmutableArray = "global::System.Collections.Immutable.ImmutableArray<T>";
        private const string ImmutableHashSet = "global::System.Collections.Immutable.ImmutableHashSet<T>";
        private const string ImmutableList = "global::System.Collections.Immutable.ImmutableList<T>";
        private const string ImmutableSortedSet = "global::System.Collections.Immutable.ImmutableSortedSet<T>";
        private const string ImmutableInterfacePrefix = "IImmutable";
        private const string NonGenericCollection = "global::System.Collections.ICollection";
        private const string NonGenericEnumerable = "global::System.Collections.IEnumerable";
        private const string NonGenericList = "global::System.Collections.IList";
        private const int ExpectedArgumentsForCollectionType = 1;

        private static readonly string[] _collections =
        {
            Collection,
            Enumerable,
            ImmutableArray,
            ImmutableHashSet,
            ImmutableList,
            ImmutableSortedSet,
            ListInterface,
            ReadOnlyCollection,
            ReadOnlyList,
        };

        private static readonly IsMatch[] _strategies =
        {
            IsArray,
            IsEnumerable,
            IsCollection,
        };

        private static readonly SymbolDisplayFormat _fullyQualifiedNonNullable = new SymbolDisplayFormat(
            globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
            typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
            genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters | SymbolDisplayGenericsOptions.IncludeVariance,
            miscellaneousOptions: SymbolDisplayMiscellaneousOptions.ExpandNullable | SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

        private delegate bool IsMatch(Compilation compilation, Kind kind, IPropertySymbol property, CancellationToken cancellationToken);

        /// <summary>
        /// Gets information relating to the data type captured by the property in the form of a <see cref="Kind"/>.
        /// </summary>
        /// <param name="property">The property from which the type infromation is to be obtained.</param>
        /// <param name="compilation">The <see cref="Compilation"/> used to determine if the data type allows for internal construction.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> that can be used to cancel the operation.</param>
        /// <returns>The <see cref="Kind"/> that encapsulates the information relating to the data type of the <paramref name="property"/>.</returns>
        public static Kind GetKind(this IPropertySymbol property, Compilation compilation, CancellationToken cancellationToken)
        {
            _ = property.MustNotBeNull(message: GetKindPropertyRequired);
            _ = compilation.MustNotBeNull(message: GetKindCompilationRequired);

            bool hasSkipAutoInitialization = property.HasSkipAutoInitialization();
            bool hasInitialization = property.TryGetInitialization(out string initialization);

            string typeInitialization = initialization;
            bool hasTypeInitialization = !hasInitialization && property.Type.TryGetInitialization(out typeInitialization);

            bool isOnlyNonGenericCollection = property.IsOnlyNonGenericCollectionType();
            bool isBuildable = !isOnlyNonGenericCollection
                && (property.Type.IsBuildable(compilation, cancellationToken)
                    || hasInitialization
                    || hasTypeInitialization);

            string effectiveInitialization = hasInitialization
                ? initialization
                : typeInitialization;

            var kind = new Kind
            {
                Pattern = Pattern.Scalar,
                Type = new Type
                {
                    Initialization = GetInitialization(effectiveInitialization, property.Type),
                    IsFrameworkType = isOnlyNonGenericCollection || property.Type.IsFrameworkType(),
                    IsNullable = property.Type.IsNullable(),
                    IsValueType = property.Type.IsValueType(),
                    Name = property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                },
            };

            kind.Type.IsBuildable = !hasSkipAutoInitialization
                && !property.HasSkipAutoInitialization()
                && isBuildable;

            _ = Array.Exists(_strategies, strategy => strategy(compilation, kind, property, cancellationToken));

            return kind;
        }

        private static bool IsArray(Compilation compilation, Kind kind, IPropertySymbol property, CancellationToken cancellationToken)
        {
            if (!(property.Type is IArrayTypeSymbol array))
            {
                return false;
            }

            kind.Pattern = Pattern.Array;
            kind.Member = GetType(compilation, array.ElementType, cancellationToken);

            return true;
        }

        private static bool IsCollection(Compilation compilation, Kind kind, IPropertySymbol property, CancellationToken cancellationToken)
        {
            bool canBuildCollection = !property.HasImmutableCollectionContract()
                && kind.Type.IsBuildable;

            if (!canBuildCollection || !property.IsType(out ITypeSymbol type, Collection))
            {
                return false;
            }

            kind.Pattern = Pattern.Collection;
            kind.Member = GetType(compilation, type, cancellationToken);

            return true;
        }

        private static bool IsEnumerable(Compilation compilation, Kind kind, IPropertySymbol property, CancellationToken cancellationToken)
        {
            if (GetSupportedCollectionType(property.Type) is INamedTypeSymbol type)
            {
                kind.Pattern = Pattern.Enumerable;
                kind.Member = GetType(compilation, type.TypeArguments[0], cancellationToken);

                return true;
            }

            return false;
        }

        private static Type GetType(Compilation compilation, ITypeSymbol type, CancellationToken cancellationToken)
        {
            bool hasInitialization = type.TryGetInitialization(out string initialization);

            bool isBuildable = (hasInitialization || type.IsBuildable(compilation, cancellationToken))
                && !type.HasAttribute(Name);

            return new Type
            {
                Initialization = GetInitialization(initialization, type),
                IsBuildable = isBuildable && !type.HasAttribute(Name),
                IsFrameworkType = type.IsFrameworkType(),
                IsNullable = type.IsNullable(),
                IsValueType = type.IsValueType(),
                Name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            };
        }

        private static string GetInitialization(string initialization, ITypeSymbol type)
        {
            return GetInitialization(initialization, name => $"new {name}()", type);
        }

        private static string GetInitialization(string initialization, Func<string, string> initializer, ITypeSymbol type)
        {
            if (!string.IsNullOrWhiteSpace(initialization))
            {
                return initialization;
            }

            string name;

            if (type is INamedTypeSymbol named && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                type = named.TypeArguments[0].WithNullableAnnotation(NullableAnnotation.NotAnnotated);
            }

            name = type.ToDisplayString(NullableFlowState.NotNull, _fullyQualifiedNonNullable);

            return initializer(name);
        }

        private static INamedTypeSymbol GetSupportedCollectionType(ITypeSymbol type)
        {
            if (!(type is INamedTypeSymbol named))
            {
                return default;
            }

            bool isSupportedCollection = named.TypeArguments.Length == ExpectedArgumentsForCollectionType
                && named.OriginalDefinition.IsType(_collections);

            return isSupportedCollection ? named : default;
        }

        private static bool HasGenericCollectionType(this IPropertySymbol property)
        {
            bool isGenericCollection = GetSupportedCollectionType(property.Type) != default;

            return isGenericCollection
                || property.Type.AllInterfaces.Any(@interface => GetSupportedCollectionType(@interface) != default);
        }

        private static bool HasImmutableCollectionContract(this IPropertySymbol property)
        {
            return property.Type.IsImmutableCollectionContract()
                || property.Type.AllInterfaces.Any(@interface => @interface.IsImmutableCollectionContract());
        }

        private static bool IsImmutableCollectionContract(this ITypeSymbol type)
        {
            return type is INamedTypeSymbol named
                && named.Name.StartsWith(ImmutableInterfacePrefix, StringComparison.Ordinal);
        }

        private static bool IsOnlyNonGenericCollectionType(this IPropertySymbol property)
        {
            return property.IsNonGenericType(NonGenericCollection, NonGenericEnumerable, NonGenericList)
                && !property.HasGenericCollectionType();
        }

        private static bool IsType(this IPropertySymbol property, out ITypeSymbol element, params string[] names)
        {
            foreach (INamedTypeSymbol @interface in property.Type.AllInterfaces
                .Where(@interface => @interface.TypeArguments.Length == ExpectedArgumentsForCollectionType))
            {
                if (@interface.OriginalDefinition is INamedTypeSymbol type && type.IsType(names))
                {
                    element = @interface.TypeArguments[0];

                    return true;
                }
            }

            element = property.Type;

            return false;
        }

        private static bool IsType(this INamedTypeSymbol type, params string[] names)
        {
            string name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            return Array.Exists(names, candidate => candidate.Equals(name));
        }

        private static bool IsNonGenericType(this IPropertySymbol property, params string[] names)
        {
            if (property.Type is INamedTypeSymbol type && type.IsType(names))
            {
                return true;
            }

            return property.Type
                .AllInterfaces
                .Where(@interface => @interface.TypeArguments.Length == 0)
                .Any(@interface => @interface.IsType(names));
        }
    }
}