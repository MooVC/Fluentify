namespace Fluentify.Semantics;

using Light.GuardClauses;
using Microsoft.CodeAnalysis;

internal static partial class ITypeSymbolExtensions
{
    public static bool IsNullable(this ITypeSymbol type)
    {
        _ = type.MustNotBeNull(message: ITypeSymbolExtensions_IsNullable_Resources.IsNullableTypeRequired);

        return type.NullableAnnotation == NullableAnnotation.Annotated
             || type.SpecialType == SpecialType.System_Nullable_T
             || type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
    }
}