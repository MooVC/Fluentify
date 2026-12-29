namespace Fluentify.Syntax
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using static Fluentify.Syntax.AttributeDataExtensions_Resources;

    /// <summary>
    /// Provides extensions relating to <see cref="AttributeData"/>.
    /// </summary>
    internal static partial class AttributeDataExtensions
    {
        private const int RequiredArgumentsForAutoInitiation = 1;

        /// <summary>
        /// Attempts to extract the member name from the specified attribute data, if present.
        /// </summary>
        /// <param name="attribute">The attribute data from which to retrieve the member name.</param>
        /// <param name="member">When this method returns, contains the extracted member name if found; otherwise, an empty string.</param>
        /// <returns><see langword="true" /> if the member name was successfully extracted; otherwise, <see langword="false" />.</returns>
        /// <remarks>
        /// This method inspects both the syntax and constructor arguments of the attribute to determine
        /// the member name. It returns <see langword="false" /> if the attribute does not contain a recognizable member name.
        /// </remarks>
        public static bool TryGetMember(this AttributeData attribute, out string member)
        {
            _ = attribute.MustNotBeNull(message: TryGetMemberAttributeRequired);

            member = string.Empty;

            var syntax = attribute.ApplicationSyntaxReference?.GetSyntax() as AttributeSyntax;
            SeparatedSyntaxList<AttributeArgumentSyntax> arguments = syntax?.ArgumentList?.Arguments ?? default;
            bool hasSingleArgument = arguments.Count == RequiredArgumentsForAutoInitiation;

            if (hasSingleArgument)
            {
                AttributeArgumentSyntax argument = arguments[0];

                member = argument.Expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression)
                    ? literal.Token.ValueText
                    : argument.Expression.ToString();

                return !string.IsNullOrWhiteSpace(member);
            }

            bool hasSingleConstructorArgument = attribute.ConstructorArguments.Length == RequiredArgumentsForAutoInitiation;

            if (hasSingleConstructorArgument && attribute.ConstructorArguments[0].Value is string value)
            {
                member = value;

                return !string.IsNullOrWhiteSpace(value);
            }

            return false;
        }
    }
}