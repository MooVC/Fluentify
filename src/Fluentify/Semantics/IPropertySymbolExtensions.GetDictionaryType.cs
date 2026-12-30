namespace Fluentify.Semantics
{
    using System.Linq;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;

    internal static partial class IPropertySymbolExtensions
    {
        private static void ConfigureDictionary(
            this IPropertySymbol property,
            Compilation compilation,
            Kind kind,
            string initialization,
            INamedTypeSymbol subject)
        {
            if (!(property.Type is INamedTypeSymbol type) || type.TypeArguments.Length != 2)
            {
                return;
            }

            if (!IsSupportedDictionary(type, out bool immutable))
            {
                return;
            }

            type = ResolveDictionaryArguments(type, subject, compilation);
            SymbolDisplayFormat format = GetArgumentFormat(compilation);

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
                KeyArgumentCast = GetArgumentCast(key, compilation),
                KeyType = keyType,
                RequiresKeyGuard = !key.IsValueType || key.IsNullable(),
                RequiresValueGuard = RequiresDictionaryValueGuard(value),
                ValueArgumentCast = GetArgumentCast(value, compilation),
                ValueType = valueType,
            };
        }

        private static INamedTypeSymbol ResolveDictionaryArguments(INamedTypeSymbol type, INamedTypeSymbol subject, Compilation compilation)
        {
            if (!type.TypeArguments.Any(argument => argument.TypeKind == TypeKind.Dynamic) || !ShadowsDynamic(subject, compilation))
            {
                return type;
            }

            INamedTypeSymbol runtimeType = compilation.GetSpecialType(SpecialType.System_Object);
            ITypeSymbol[] arguments = type.TypeArguments
                .Select(argument => argument.TypeKind == TypeKind.Dynamic ? runtimeType.WithNullableAnnotation(argument.NullableAnnotation) : argument)
                .ToArray();

            return type.ConstructedFrom.Construct(arguments);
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