namespace Fluentify.Semantics
{
    using System.Threading;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;

    internal static partial class IPropertySymbolExtensions
    {
        internal static Property ToProperty(
            this IPropertySymbol property,
            Compilation compilation,
            CancellationToken cancellationToken,
            IPropertySymbol definition = default)
        {
            definition = definition ?? property;
            Kind kind = property.GetKind(compilation, cancellationToken);
            bool isIgnored = definition.HasIgnore();
            bool isHidden = !isIgnored && definition.HasHide();
            string descriptor = isIgnored ? default : definition.GetDescriptor();

            return new Property
            {
                Accessibility = property.DeclaredAccessibility,
                Descriptor = descriptor ?? definition.GetDefaultDescriptor(),
                IsHidden = isHidden,
                IsIgnored = isIgnored,
                Kind = kind,
                Name = property.Name,
                ThrowsWhenValueIsNull = property.ThrowsWhenValueIsNull(),
            };
        }
    }
}