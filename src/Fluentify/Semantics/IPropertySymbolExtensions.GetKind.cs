namespace Fluentify.Semantics
{
    using System;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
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

        private static readonly SymbolDisplayFormat _nullableArgumentFormat = SymbolDisplayFormat.FullyQualifiedFormat
            .WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions
                | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

        private static readonly SymbolDisplayFormat _fullyQualifiedNonNullable = new SymbolDisplayFormat(
            globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
            typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
            genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters | SymbolDisplayGenericsOptions.IncludeVariance,
            miscellaneousOptions: SymbolDisplayMiscellaneousOptions.ExpandNullable | SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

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

            return property.GetKind(compilation, cancellationToken, property.HasSkipAutoInitialization(), property.ContainingType);
        }

        internal static ITypeSymbol GetElementType(this IPropertySymbol property, bool isBuildable, out Pattern pattern)
        {
            if (property.Type is IArrayTypeSymbol array && array.IsSZArray)
            {
                pattern = Pattern.Array;

                return array.ElementType;
            }

            if (GetSupportedCollectionType(property.Type) is INamedTypeSymbol type)
            {
                pattern = Pattern.Enumerable;

                return type.TypeArguments[0];
            }

            bool canBuildCollection = isBuildable && !property.HasImmutableCollectionContract();

            if (canBuildCollection && property.IsType(out ITypeSymbol element, Collection))
            {
                pattern = Pattern.Collection;

                return element;
            }

            pattern = Pattern.Scalar;

            return default;
        }

        private static string GetArgumentCast(ITypeSymbol type, Compilation compilation)
        {
            if (type.TypeKind != TypeKind.Dynamic)
            {
                return string.Empty;
            }

            string target = compilation
                .GetSpecialType(SpecialType.System_Object)
                .WithNullableAnnotation(type.NullableAnnotation)
                .ToDisplayString(GetArgumentFormat(compilation));

            return $"({target})";
        }

        private static SymbolDisplayFormat GetArgumentFormat(Compilation compilation)
        {
            bool supportsNullability = compilation is CSharpCompilation csharp && csharp.LanguageVersion >= LanguageVersion.CSharp8;

            return supportsNullability ? _nullableArgumentFormat : SymbolDisplayFormat.FullyQualifiedFormat;
        }

        private static Kind GetKind(
            this IPropertySymbol property,
            Compilation compilation,
            CancellationToken cancellationToken,
            bool skipsAutoInitialization,
            INamedTypeSymbol subject)
        {
            string initialization = string.Empty;
            bool hasInitialization = !skipsAutoInitialization
                && (property.TryGetInitialization(out initialization) || property.Type.TryGetInitialization(out initialization));
            bool isOnlyNonGenericCollection = property.IsOnlyNonGenericCollectionType();
            bool isBuildable = !skipsAutoInitialization
                && !isOnlyNonGenericCollection
                && (hasInitialization || property.Type.IsBuildable(compilation, cancellationToken));

            ITypeSymbol displayedType = GetDisplayedType(property.Type, subject, compilation);
            ITypeSymbol element = property.GetElementType(isBuildable, out Pattern pattern);
            string typeName = GetDisplayedName(displayedType, property.Type, compilation, pattern);
            var kind = new Kind
            {
                Pattern = pattern,
                Type = new Type
                {
                    ArgumentCast = GetArgumentCast(property.Type, compilation),
                    Initialization = GetPropertyInitialization(initialization, displayedType, pattern, typeName),
                    IsBuildable = isBuildable,
                    IsFrameworkType = isOnlyNonGenericCollection || property.Type.IsFrameworkType(),
                    IsNullable = property.Type.IsNullable(),
                    IsValueType = property.Type.IsValueType(),
                    Name = typeName,
                },
            };

            if (element != default)
            {
                ITypeSymbol displayedElement = GetDisplayedType(element, subject, compilation);
                kind.Member = GetType(compilation, displayedElement, cancellationToken);
                kind.Member.Name = GetDisplayedName(displayedElement, element, compilation, pattern);
                kind.NestedArrayType = GetNestedArrayType(displayedElement, compilation);
                kind.RequiresInterfaceAdd = pattern == Pattern.Collection && !HasPublicAdd(property.Type, element);
            }

            ConfigureDictionary(displayedType, compilation, kind, initialization);

            return kind;
        }

        private static string GetDisplayedName(ITypeSymbol displayed, ITypeSymbol declared, Compilation compilation, Pattern pattern)
        {
            if (pattern != Pattern.Scalar || displayed is IArrayTypeSymbol || !ReferenceEquals(displayed, declared))
            {
                return displayed
                    .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                    .ToDisplayString(GetArgumentFormat(compilation));
            }

            return displayed.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        private static string GetPropertyInitialization(string initialization, ITypeSymbol type, Pattern pattern, string typeName)
        {
            if (pattern == Pattern.Collection && string.IsNullOrWhiteSpace(initialization))
            {
                return $"new {typeName}()";
            }

            return GetInitialization(initialization, type);
        }

        private static string GetNestedArrayType(ITypeSymbol element, Compilation compilation)
        {
            if (!(element is IArrayTypeSymbol))
            {
                return default;
            }

            return compilation
                .CreateArrayTypeSymbol(element, 1, element.NullableAnnotation)
                .ToDisplayString(GetArgumentFormat(compilation));
        }

        private static bool HasPublicAdd(ITypeSymbol collection, ITypeSymbol element)
        {
            for (ITypeSymbol type = collection; type != default; type = type.BaseType)
            {
                bool hasAdd = type
                    .GetMembers("Add")
                    .OfType<IMethodSymbol>()
                    .Where(method => method.DeclaredAccessibility == Accessibility.Public && !method.IsStatic)
                    .Where(method => method.Arity == 0 && method.Parameters.Length == 1)
                    .Any(method => SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, element));

                if (hasAdd)
                {
                    return true;
                }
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