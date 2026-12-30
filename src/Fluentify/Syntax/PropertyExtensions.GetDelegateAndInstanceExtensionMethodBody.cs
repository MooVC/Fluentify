namespace Fluentify.Syntax
{
    using Fluentify.Model;

    using static Fluentify.Syntax.PropertyExtensions_Resources;

    internal static partial class PropertyExtensions
    {
        private static string GetDelegateAndInstanceExtensionMethodBody(this Property property, Type type, string assignment)
        {
            if (type.IsFrameworkType)
            {
                return default;
            }

            if (property.Kind.Pattern != Pattern.Scalar && !type.IsBuildable)
            {
                return default;
            }

            return string.Format(DelegateAndInstanceMethodBody, GetParameterNullCheck("builder", "builder"), assignment, type.BuilderArgumentCast);
        }
    }
}