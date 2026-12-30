namespace Fluentify.Semantics
{
    using System.Collections.Generic;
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
            ISymbol[] sources = definition
                .GetAttributeSources(subject, cancellationToken)
                .ToArray();
            bool skipsAutoInitialization = sources.Any(source => source.HasAttribute(SkipAutoInitializationAttributeGenerator.Name))
                || SkipsAutoInitialization(property.Type);
            Kind kind = property.GetKind(compilation, cancellationToken, skipsAutoInitialization, subject);
            bool isIgnored = sources.Any(source => source.HasIgnore());
            bool isHidden = !isIgnored && sources.Any(source => source.HasAttribute(HideAttributeGenerator.Name));
            AttributeData attribute = sources
                .Select(source => source.GetAttribute(DescriptorAttributeGenerator.Name))
                .FirstOrDefault(candidate => candidate != default);
            string descriptor = isIgnored ? default : definition.GetDescriptor(attribute);
            descriptor = descriptor ?? definition.GetDefaultDescriptor();

            if (property.Type.TypeKind == TypeKind.Dynamic)
            {
                ConfigureDynamic(kind.Type, subject, descriptor, compilation);
            }

            return new Property
            {
                Accessibility = property.DeclaredAccessibility,
                Descriptor = descriptor,
                HasCollectionOptions = attribute?.NamedArguments.IsEmpty == false,
                IsHidden = isHidden,
                IsIgnored = isIgnored,
                Kind = kind,
                Name = property.Name,
                SkipsAutoInitialization = skipsAutoInitialization,
                ThrowsWhenValueIsNull = property.ThrowsWhenValueIsNull(sources),
                ValueParameter = GetValueParameter(subject, kind),
            };
        }

        private static string GetValueParameter(INamedTypeSymbol subject, Kind kind)
        {
            const string Value = "value";

            if (kind.Dictionary == default || !subject.IsGenericType)
            {
                return Value;
            }

            var reserved = new HashSet<string>();

            for (INamedTypeSymbol type = subject; type != default; type = type.ContainingType)
            {
                reserved.UnionWith(type.TypeParameters.Select(parameter => parameter.Name));
            }

            return ParameterName.Available(reserved, Value);
        }
    }
}