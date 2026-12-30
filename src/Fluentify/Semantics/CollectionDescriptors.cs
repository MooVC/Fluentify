namespace Fluentify.Semantics
{
    using System.Collections.Generic;
    using System.Threading;
    using Fluentify.Model;
    using Fluentify.Semantics.Shortcut;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using static Fluentify.Semantics.CollectionDescriptors_Resources;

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
            if (property == default || property.Kind.Pattern == Pattern.Scalar)
            {
                return CollectionRequired;
            }

            // A factory can return a shared or pre-populated instance. These operations need their own collection.
            bool requiresConstructor = property.Kind.Pattern == Pattern.Collection
                && !symbol.Type.IsBuildable(compilation, cancellationToken);

            if (requiresConstructor)
            {
                return ConstructorRequired;
            }

            string clear = GetName(attribute, DescriptorAttributeGenerator.Clear);
            string replace = GetName(attribute, DescriptorAttributeGenerator.Replace);
            string error = Validate(clear, DescriptorAttributeGenerator.Clear, members)
                ?? Validate(replace, DescriptorAttributeGenerator.Replace, members);

            if (error != default)
            {
                return error;
            }

            if (clear != default && clear == replace)
            {
                return string.Format(NameConflict, clear);
            }

            property.ClearDescriptor = clear;
            property.ReplaceDescriptor = replace;

            return default;
        }

        private static string GetName(AttributeData attribute, string option)
        {
            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                if (argument.Key == option)
                {
                    return argument.Value.Value as string ?? string.Empty;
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

        private static string Validate(string name, string option, Members members)
        {
            if (name == default)
            {
                return default;
            }

            if (!IsValidName(name))
            {
                return string.Format(InvalidName, option);
            }

            bool replace = option == DescriptorAttributeGenerator.Replace;

            return members.ConflictsWithCollectionUpdate(name, replace) ? string.Format(NameConflict, name) : default;
        }
    }
}