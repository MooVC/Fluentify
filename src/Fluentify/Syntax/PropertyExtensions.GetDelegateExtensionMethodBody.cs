namespace Fluentify.Syntax
{
    using Fluentify.Model;

    using static Fluentify.Syntax.PropertyExtensions_Resources;

    internal static partial class PropertyExtensions
    {
        private static string GetDelegateExtensionMethodBody(this Property property, Type type, string assignment)
        {
            if (type.IsFrameworkType)
            {
                return default;
            }

            if (property.Kind.Pattern == Pattern.Scalar)
            {
                return property.GetScalarDelegateExtensionMethodBody(type, assignment);
            }

            if (!type.IsBuildable)
            {
                return default;
            }

            return string.Format(DelegateMethodBody, GetParameterNullCheck("builder", "builder"), type.Initialization, property.Descriptor);
        }
    }
}