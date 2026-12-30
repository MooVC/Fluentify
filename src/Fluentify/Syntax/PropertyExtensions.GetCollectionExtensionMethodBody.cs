namespace Fluentify.Syntax
{
    using System;
    using Fluentify.Model;

    using static Fluentify.Syntax.PropertyExtensions_Resources;

    internal static partial class PropertyExtensions
    {
        private static string GetCollectionExtensionMethodBody(this Property property, Func<Property, string> scalar)
        {
            if (property.Kind.Pattern != Pattern.Collection || property.Kind.Dictionary != default)
            {
                return default;
            }

            string body = scalar(property);

            if (body is null)
            {
                return default;
            }

            Kind kind = property.Kind;

            return string.Format(CollectionMethodBody, GetParameterNullCheck("values", "values"), kind, kind.Type.Initialization, property.Name, body);
        }
    }
}