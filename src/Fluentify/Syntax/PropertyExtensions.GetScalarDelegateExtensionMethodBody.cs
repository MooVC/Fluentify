namespace Fluentify.Syntax;

using Fluentify.Model;
using Microsoft.CodeAnalysis.CSharp;

using static Fluentify.Syntax.PropertyExtensions_Resources;

internal static partial class PropertyExtensions
{
    private static string GetScalarDelegateExtensionMethodBody(this Property property, Type type)
    {
        string initializer = string.Empty;

        if (!type.IsValueType)
        {
            initializer = type.IsBuildable
                ? string.Format(ScalarDelegateInitializationBody, type.Initialization)
                : string.Format(ScalarDelegateUnbuildableBody, SymbolDisplay.FormatLiteral(
                    ScalarDelegateInstanceRequired,
                    quote: true));
            initializer = string.Concat(initializer, "\n\n");
        }

        return string.Format(ScalarDelegateMethodBody, GetParameterNullCheck("builder", "builder"), property.Name, initializer, property.Descriptor);
    }
}