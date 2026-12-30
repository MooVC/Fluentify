namespace Fluentify.Semantics
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Fluentify.Semantics.Shortcut;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using static Fluentify.Semantics.CollectionDescriptors_Resources;
    using Descriptor = Fluentify.DescriptorAttributeGenerator;

    /// <summary>
    /// Validates collection operations after the subject's append methods and shortcuts are known.
    /// </summary>
    internal static class CollectionDescriptors
    {
        internal static string Bind(
            AttributeData attribute,
            IPropertySymbol symbol,
            Property property,
            Members members,
            Compilation compilation,
            CancellationToken cancellationToken)
        {
            string error = ValidateTarget(attribute, symbol, property, compilation, cancellationToken)
                ?? ValidateNames(attribute, members);

            if (error != default)
            {
                return error;
            }

            property.ClearDescriptor = GetName(attribute, Descriptor.Clear);
            property.RemoveDescriptor = GetName(attribute, Descriptor.Remove);
            property.ReplaceDescriptor = GetName(attribute, Descriptor.Replace);
            property.SetDescriptor = GetName(attribute, Descriptor.Set);

            return default;
        }

        private static string GetName(AttributeData attribute, string option)
        {
            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                if (argument.Key == option)
                {
                    return argument.Value.Value as string;
                }
            }

            return default;
        }

        private static bool IsValidName(string name)
        {
            return name != default
                && SyntaxFacts.IsValidIdentifier(name)
                && DescriptorAttributeGenerator.Pattern.IsMatch(name);
        }

        private static string ValidateNames(AttributeData attribute, Members members)
        {
            var names = new HashSet<string>();

            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                string name = argument.Value.Value as string;

                if (!IsValidName(name))
                {
                    return string.Format(InvalidName, argument.Key);
                }

                bool parameterless = argument.Key == Descriptor.Clear;

                if (!names.Add(name) || members.ConflictsWithCollectionUpdate(name, parameterless))
                {
                    return string.Format(NameConflict, name);
                }
            }

            return default;
        }

        private static string ValidateTarget(
            AttributeData attribute,
            IPropertySymbol symbol,
            Property property,
            Compilation compilation,
            CancellationToken cancellationToken)
        {
            if (property?.Kind.Dictionary != default)
            {
                return default;
            }

            bool requiresDictionary = attribute.NamedArguments.Any(argument =>
                argument.Key == Descriptor.Set || argument.Key == Descriptor.Remove);

            if (requiresDictionary)
            {
                return DictionaryRequired;
            }

            if (property == default || property.Kind.Pattern == Pattern.Scalar)
            {
                return CollectionRequired;
            }

            bool cannotConstructFreshCollection = property.Kind.Pattern == Pattern.Collection
                && !symbol.Type.IsBuildable(compilation, cancellationToken);

            return cannotConstructFreshCollection ? ConstructorRequired : default;
        }
    }
}