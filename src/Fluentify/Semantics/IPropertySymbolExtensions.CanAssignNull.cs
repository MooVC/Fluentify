namespace Fluentify.Semantics
{
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;

    internal static partial class IPropertySymbolExtensions
    {
        internal static bool CanAssignNull(this IPropertySymbol property, Property model)
        {
            bool isNullableValueType = property.Type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
            bool canRepresentNull = property.Type.IsReferenceType || isNullableValueType;

            return canRepresentNull && !model.ThrowsWhenValueIsNull;
        }
    }
}