namespace Fluentify.Semantics
{
    using System.Linq;
    using System.Text.RegularExpressions;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Fluentify.Semantics.ITypeSymbolExtensions_Resources;

    internal static partial class ITypeSymbolExtensions
    {
        private const int ExpectedParametersForFactoryMethod = 0;

        private static readonly Regex _nameof = new Regex(
            @"^nameof\(\s*([A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)*)\s*\)$",
            RegexOptions.CultureInvariant);

        /// <summary>
        /// Attempts to resolve a static parameterless method or static property on the specified type that returns the type
        /// itself, and constructs an initialization expression if successful.
        /// </summary>
        /// <param name="source">The type symbol to search for a static member. Can be <see langword="null"/>.</param>
        /// <param name="member">The name of the static method or property to resolve. Must not be <see langword="null" />, empty, or whitespace.</param>
        /// <param name="initialization">When this method returns <see langword="true"/>, contains the constructed initialization expression for the
        /// resolved member; otherwise, contains the default value.</param>
        /// <returns>
        /// <see langword="true" /> if a suitable static method or property is found and an initialization expression is constructed;
        /// otherwise, <see langword="false" />.
        /// </returns>
        /// <remarks>
        /// This method only considers static members of the specified type that either are parameterless
        /// methods or properties returning the type itself. If multiple matching members exist, only the first one found is used.
        /// </remarks>
        public static bool TryResolve(this ITypeSymbol source, ref string member, out string initialization)
        {
            return source.TryResolve(source, ref member, out initialization);
        }

        /// <summary>
        /// Attempts to resolve a static parameterless method or static property on the specified type that returns the type
        /// itself, and constructs an initialization expression if successful.
        /// </summary>
        /// <param name="source">The type symbol to search for a static member. Can be <see langword="null"/>.</param>
        /// <param name="type">The type symbol required for instantiation. Can be <see langword="null"/>.</param>
        /// <param name="member">The name of the static method or property to resolve. Must not be <see langword="null" />, empty, or whitespace.</param>
        /// <param name="initialization">When this method returns <see langword="true"/>, contains the constructed initialization expression for the
        /// resolved member; otherwise, contains the default value.</param>
        /// <returns>
        /// <see langword="true" /> if a suitable static method or property is found and an initialization expression is constructed;
        /// otherwise, <see langword="false" />.
        /// </returns>
        /// <remarks>
        /// This method only considers static members of the specified type that either are parameterless
        /// methods or properties returning the type itself. If multiple matching members exist, only the first one found is used.
        /// </remarks>
        public static bool TryResolve(this ITypeSymbol source, ITypeSymbol type, ref string member, out string initialization)
        {
            _ = member.MustNotBeNull(message: TryResolveMemberRequired);

            initialization = string.Empty;

            if (source is null || type is null || string.IsNullOrWhiteSpace(member))
            {
                return false;
            }

            member = member.Extract();
            string name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            ISymbol factory = source
                .GetMembers(member)
                .Where(candidate => candidate.IsStatic && candidate.DeclaredAccessibility >= Accessibility.Internal)
                .FirstOrDefault(candidate => SymbolEqualityComparer.Default.Equals(GetFactoryType(candidate), type));

            if (factory is null)
            {
                return false;
            }

            string invocation = factory is IMethodSymbol ? "()" : string.Empty;
            initialization = $"{name}.{member}{invocation}";

            return true;
        }

        private static ITypeSymbol GetFactoryType(ISymbol candidate)
        {
            switch (candidate)
            {
                case IMethodSymbol method when method.Parameters.Length == ExpectedParametersForFactoryMethod:
                    return method.ReturnType;
                case IPropertySymbol property:
                    return property.Type;
                case IFieldSymbol field:
                    return field.Type;
                default:
                    return default;
            }
        }

        private static string Extract(this string member)
        {
            if (string.IsNullOrWhiteSpace(member))
            {
                return string.Empty;
            }

            Match match = _nameof.Match(member);

            return match.Success
                ? match.Groups[1].Value
                : member;
        }
    }
}