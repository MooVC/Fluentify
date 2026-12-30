namespace Fluentify.Syntax
{
    using System;
    using Fluentify.Model;

    internal static partial class PropertyExtensions
    {
        private static string GetScalarExtensionMethodBody(this Property property, Func<Property, string> scalar)
        {
            if (property.Kind.Pattern == Pattern.Scalar || property.Kind.Dictionary != default)
            {
                return scalar(property);
            }

            return default;
        }
    }
}