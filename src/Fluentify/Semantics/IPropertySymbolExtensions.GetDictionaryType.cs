namespace Fluentify.Semantics
{
    using System.Linq;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;

    internal static partial class IPropertySymbolExtensions
    {
        private static readonly SymbolDisplayFormat _dictionaryFormat = SymbolDisplayFormat.FullyQualifiedFormat
            .WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions
                | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

        private static void ConfigureDictionary(this IPropertySymbol property, Compilation compilation, Kind kind, string initialization)
        {
            if (!(property.Type is INamedTypeSymbol type) || type.TypeArguments.Length != 2)
            {
                return;
            }

            if (!IsSupportedDictionary(type, out bool immutable))
            {
                return;
            }

            bool supportsNullability = compilation is CSharpCompilation csharp && csharp.LanguageVersion >= LanguageVersion.CSharp8;
            SymbolDisplayFormat format = supportsNullability ? _dictionaryFormat : SymbolDisplayFormat.FullyQualifiedFormat;

            kind.Type.Name = type
                .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                .ToDisplayString(format);

            kind.Dictionary = GetDictionaryType(type, kind.Type.Name, format, immutable, compilation);

            if (kind.Pattern == Pattern.Collection)
            {
                kind.Member.Name = kind.Dictionary.EntryType;
            }

            if (string.IsNullOrWhiteSpace(initialization))
            {
                kind.Type.Initialization = kind.Dictionary.EmptyExpression;
            }
        }

        private static string GetDictionaryArgumentCast(ITypeSymbol type, SymbolDisplayFormat format, Compilation compilation)
        {
            if (type.TypeKind != TypeKind.Dynamic)
            {
                return string.Empty;
            }

            string target = compilation
                .GetSpecialType(SpecialType.System_Object)
                .WithNullableAnnotation(type.NullableAnnotation)
                .ToDisplayString(format);

            return $"({target})";
        }

        private static DictionaryType GetDictionaryType(INamedTypeSymbol type, string name, SymbolDisplayFormat format, bool immutable, Compilation compilation)
        {
            ITypeSymbol key = type.TypeArguments[0];
            ITypeSymbol value = type.TypeArguments[1];
            string keyType = key.ToDisplayString(format);
            string valueType = value.ToDisplayString(format);

            return new DictionaryType
            {
                ConcreteType = type.TypeKind == TypeKind.Interface
                    ? $"global::System.Collections.Immutable.ImmutableDictionary<{keyType}, {valueType}>"
                    : name,
                IsImmutable = immutable,
                KeyArgumentCast = GetDictionaryArgumentCast(key, format, compilation),
                KeyType = keyType,
                RequiresKeyGuard = !key.IsValueType || key.IsNullable(),
                RequiresValueGuard = RequiresDictionaryValueGuard(value),
                ValueArgumentCast = GetDictionaryArgumentCast(value, format, compilation),
                ValueType = valueType,
            };
        }

        private static bool RequiresDictionaryValueGuard(ITypeSymbol value)
        {
            if (value.IsValueType || value.IsNullable())
            {
                return false;
            }

            if (!(value is ITypeParameterSymbol parameter))
            {
                return true;
            }

            bool requiresNonNullableClass = parameter.HasReferenceTypeConstraint
                && parameter.ReferenceTypeConstraintNullableAnnotation != NullableAnnotation.Annotated;

            return requiresNonNullableClass
                || parameter.HasNotNullConstraint
                || parameter.ConstraintTypes.Any(constraint => !constraint.IsNullable());
        }

        private static bool IsSupportedDictionary(INamedTypeSymbol type, out bool immutable)
        {
            immutable = false;

            switch (type.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            {
                case "global::System.Collections.Generic.Dictionary<TKey, TValue>":
                case "global::System.Collections.Generic.SortedDictionary<TKey, TValue>":
                case "global::System.Collections.Generic.SortedList<TKey, TValue>":

                    return true;

                case "global::System.Collections.Immutable.ImmutableDictionary<TKey, TValue>":
                case "global::System.Collections.Immutable.ImmutableSortedDictionary<TKey, TValue>":
                case "global::System.Collections.Immutable.IImmutableDictionary<TKey, TValue>":

                    immutable = true;

                    return true;

                default:

                    return false;
            }
        }
    }
}