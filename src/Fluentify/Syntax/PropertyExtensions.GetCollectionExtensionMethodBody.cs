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
            string type = kind.Type.Name;
            bool useSetComparer = IsMutableSet(type) && kind.Type.Initialization == $"new {type}()";
            string initialization = useSetComparer ? $"new {type}(subject.{property.Identifier}?.Comparer)" : kind.Type.Initialization;

            string target = kind.RequiresInterfaceAdd ? $"((global::System.Collections.Generic.ICollection<{kind.Member}>)value)" : "value";

            return string.Format(CollectionMethodBody, GetParameterNullCheck("values", "values"), kind, initialization, property.Identifier, body, target);
        }
    }
}