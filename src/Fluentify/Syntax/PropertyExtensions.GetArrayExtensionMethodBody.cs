namespace Fluentify.Syntax
{
    using System;
    using Fluentify.Model;

    using static Fluentify.Syntax.PropertyExtensions_Resources;

    internal static partial class PropertyExtensions
    {
        private static string GetArrayExtensionMethodBody(this Property property, Func<Property, string> scalar)
        {
            if (property.Kind.Pattern != Pattern.Array)
            {
                return default;
            }

            string body = scalar(property);

            if (body is null)
            {
                return default;
            }

            Kind kind = property.Kind;
            string guard = GetParameterNullCheck("values", "values");

            if (kind.NestedArrayType != default)
            {
                string initialization = Initialization.Sequence.Create(kind, property.Identifier);

                return string.Format(EnumerableMethodBody, guard, initialization, body);
            }

            return string.Format(ArrayMethodBody, guard, kind, property.Identifier, kind.Member, body);
        }
    }
}