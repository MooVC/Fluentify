namespace Fluentify.Syntax
{
    using Fluentify.Model;
    using Microsoft.CodeAnalysis.CSharp;

    using static Fluentify.Syntax.PropertyExtensions_Resources;

    internal static partial class PropertyExtensions
    {
        private static string GetScalarDelegateExtensionMethodBody(this Property property, Type type)
        {
            string guard = GetParameterNullCheck("builder", "builder");

            if (type.IsValueType)
            {
                return string.Format(DelegateMethodBody, guard, $"subject.{property.Name}", property.Descriptor);
            }

            string initializer = type.IsBuildable
                ? string.Format(ScalarDelegateInitializationBody, type.Initialization)
                : string.Format(ScalarDelegateUnbuildableBody, SymbolDisplay.FormatLiteral(ScalarDelegateInstanceRequired, quote: true));

            return string.Format(ScalarDelegateMethodBody, guard, property.Name, initializer, property.Descriptor, type.BuilderArgumentCast);
        }
    }
}