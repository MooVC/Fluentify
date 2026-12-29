namespace Fluentify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Fluentify.Semantics.ITypeSymbolExtensions_Resources;

    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Determines if the <paramref name="type"/> is a non-nullable value type.
        /// </summary>
        /// <param name="type">The type to be checked.</param>
        /// <returns>
        /// True when <paramref name="type"/> is a non-nullable value type, otherwise False.
        /// </returns>
        public static bool IsNonNullableValueType(this ITypeSymbol type)
        {
            _ = type.MustNotBeNull(message: IsNonNullableValueTypeTypeRequired);

            if (type.IsValueType())
            {
                return true;
            }

            switch (type.SpecialType)
            {
                case SpecialType.System_Boolean:
                case SpecialType.System_Byte:
                case SpecialType.System_Char:
                case SpecialType.System_DateTime:
                case SpecialType.System_Decimal:
                case SpecialType.System_Double:
                case SpecialType.System_Int16:
                case SpecialType.System_Int32:
                case SpecialType.System_Int64:
                case SpecialType.System_SByte:
                case SpecialType.System_Single:
                case SpecialType.System_UInt16:
                case SpecialType.System_UInt32:
                case SpecialType.System_UInt64:
                    return true;
                default:
                    return false;
            }
        }
    }
}