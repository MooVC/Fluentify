namespace Fluentify.Semantics
{
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;

    internal static partial class IPropertySymbolExtensions
    {
        internal static Property ToProperty(
            this IPropertySymbol property,
            Compilation compilation,
            CancellationToken cancellationToken,
            INamedTypeSymbol subject,
            IPropertySymbol definition = default)
        {
            definition = definition ?? property;
            Kind kind = property.GetKind(compilation, cancellationToken);
            ISymbol[] sources = definition
                .GetAttributeSources(subject, cancellationToken)
                .ToArray();
            bool isIgnored = sources.Any(source => source.HasIgnore());
            bool isHidden = !isIgnored && sources.Any(source => source.HasAttribute(HideAttributeGenerator.Name));
            AttributeData attribute = sources
                .Select(source => source.GetAttribute(DescriptorAttributeGenerator.Name))
                .FirstOrDefault(candidate => candidate != default);
            string descriptor = isIgnored ? default : definition.GetDescriptor(attribute);

            return new Property
            {
                Accessibility = property.DeclaredAccessibility,
                Descriptor = descriptor ?? definition.GetDefaultDescriptor(),
                HasCollectionOptions = attribute?.NamedArguments.IsEmpty == false,
                IsHidden = isHidden,
                IsIgnored = isIgnored,
                Kind = kind,
                Name = property.Name,
                ThrowsWhenValueIsNull = property.ThrowsWhenValueIsNull(),
            };
        }
    }
}