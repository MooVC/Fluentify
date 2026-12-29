namespace Fluentify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Fluentify.Semantics.ISymbolExtensions_Resources;

    internal static partial class ISymbolExtensions
    {
        /// <summary>
        /// Gets the default descriptor associated with the <paramref name="symbol"/>.
        /// </summary>
        /// <param name="symbol">The symbol for which the descriptor is to be generated.</param>
        /// <returns>
        /// The default descriptor for the <paramref name="symbol"/>.
        /// </returns>
        public static string GetDefaultDescriptor(this ISymbol symbol)
        {
            _ = symbol.MustNotBeNull(message: GetDefaultDescriptorSymbolRequired);

            return IsBoolean(symbol)
                ? symbol.Name
                : $"With{symbol.Name}";
        }

        private static bool IsBoolean(ISymbol symbol)
        {
            ITypeSymbol type = symbol is IPropertySymbol property
                ? property.Type
                : (symbol as IParameterSymbol)?.Type;

            return type != default && (IsBoolean(type) || IsNullableBoolean(type));
        }

        private static bool IsBoolean(ITypeSymbol type)
        {
            return type.SpecialType == SpecialType.System_Boolean;
        }

        private static bool IsNullableBoolean(ITypeSymbol type)
        {
            if (!(type is INamedTypeSymbol symbol))
            {
                return false;
            }

            bool isNullable = symbol.IsGenericType
                && symbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

            return isNullable && IsBoolean(symbol.TypeArguments[0]);
        }
    }
}