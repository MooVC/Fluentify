namespace Fluentify.Semantics
{
    using System.Linq;
    using System.Threading;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using static Fluentify.DescriptorAttributeGenerator;
    using static Fluentify.Semantics.IPropertySymbolExtensions_Resources;

    /// <summary>
    /// Provides extensions relating to <see cref="IPropertySymbol"/>.
    /// </summary>
    internal static partial class IPropertySymbolExtensions
    {
        /// <summary>
        /// Gets the descriptor associated with the <paramref name="property"/>.
        /// </summary>
        /// <param name="property">The property to be checked for the presence of an attribute.</param>
        /// <returns>
        /// The descriptor associated with the <paramref name="property"/>, otherwise <see langword="null"/>.
        /// </returns>
        public static string GetDescriptor(this IPropertySymbol property)
        {
            _ = property.MustNotBeNull(message: GetDescriptorPropertyRequired);

            AttributeData attribute = property.GetDescriptorAttribute(property.ContainingType, default);

            return property.GetDescriptor(attribute);
        }

        internal static string GetDescriptor(this IPropertySymbol property, AttributeData attribute)
        {
            if (attribute is null)
            {
                return default;
            }

            if (attribute.ConstructorArguments.IsEmpty && !attribute.NamedArguments.IsEmpty)
            {
                return property.GetDefaultDescriptor();
            }

            bool hasName = attribute.HasDescriptorOnConstructorArguments(out string descriptor)
                || attribute.HasDescriptorOnSyntax(out descriptor);

            if (!hasName || string.IsNullOrEmpty(descriptor))
            {
                return property.Name;
            }

            return Pattern.IsMatch(descriptor) ? descriptor : default;
        }

        internal static AttributeData GetDescriptorAttribute(
            this IPropertySymbol property,
            INamedTypeSymbol subject,
            CancellationToken cancellationToken)
        {
            return property
                .GetAttributeSources(subject, cancellationToken)
                .Select(source => source.GetAttribute(Name))
                .FirstOrDefault(attribute => attribute != default);
        }

        private static bool HasDescriptorOnConstructorArguments(this AttributeData attribute, out string value)
        {
            value = string.Empty;

            if (attribute.ConstructorArguments.Length == 0)
            {
                return false;
            }

            TypedConstant argument = attribute.ConstructorArguments.First();

            if (argument.Value is string descriptor)
            {
                value = descriptor;

                return true;
            }

            return false;
        }

        private static bool HasDescriptorOnSyntax(this AttributeData attribute, out string value)
        {
            var syntax = attribute.ApplicationSyntaxReference?.GetSyntax() as AttributeSyntax;
            SeparatedSyntaxList<AttributeArgumentSyntax> arguments = syntax?.ArgumentList?.Arguments ?? default;
            bool hasSingleArgument = arguments.Count == 1 && arguments[0].NameEquals == default;

            if (hasSingleArgument)
            {
                AttributeArgumentSyntax argument = arguments[0];

                value = argument.Expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression)
                    ? literal.Token.ValueText
                    : argument.Expression.ToString();

                return true;
            }

            value = string.Empty;

            return false;
        }
    }
}