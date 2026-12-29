namespace Fluentify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Fluentify.Semantics.ITypeSymbolExtensions_Resources;

    internal static partial class ITypeSymbolExtensions
    {
        public static bool IsNullable(this ITypeSymbol type)
        {
            _ = type.MustNotBeNull(message: IsNullableTypeRequired);

            return type.NullableAnnotation == NullableAnnotation.Annotated
                 || type.SpecialType == SpecialType.System_Nullable_T
                 || type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
        }
    }
}