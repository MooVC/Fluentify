namespace Fluentify.Syntax
{
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Fluentify.Syntax.TypeExtensions_Resources;
    using Type = Fluentify.Model.Type;

    internal static partial class TypeExtensions
    {
        public static Symbol ToSymbol(this Type type, bool supportsNullableReferenceTypes)
        {
            _ = type.MustNotBeNull(message: ToSymbolTypeRequired);

            return type
                .ToString(supportsNullableReferenceTypes)
                .ToTypeSymbol();
        }
    }
}