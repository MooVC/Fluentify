namespace Fluentify.Semantics
{
    using System.Linq;
    using Fluentify.Model;
    using Fluentify.Semantics.Shortcut;
    using Microsoft.CodeAnalysis;

    internal static partial class IPropertySymbolExtensions
    {
        private static void ConfigureDynamic(Type type, INamedTypeSymbol subject, string descriptor, Compilation compilation)
        {
            if (ShadowsDynamic(subject, compilation))
            {
                type.Name = "object";
            }
            else
            {
                type.UsesDynamicDispatch = HasInstanceSetter(subject, descriptor, compilation);
            }
        }

        private static bool HasInstanceSetter(INamedTypeSymbol subject, string descriptor, Compilation compilation)
        {
            for (INamedTypeSymbol type = subject; type != default; type = type.BaseType)
            {
                bool acceptsValue = type
                    .GetMembers(descriptor)
                    .OfType<IMethodSymbol>()
                    .Where(method => method.MethodKind == MethodKind.Ordinary && !method.IsStatic)
                    .Where(Members.AcceptsOneArgument)
                    .Any(method => compilation.IsSymbolAccessibleWithin(method, compilation.Assembly));

                if (acceptsValue)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ShadowsDynamic(INamedTypeSymbol subject, Compilation compilation)
        {
            for (INamedTypeSymbol type = subject; type != default; type = type.ContainingType)
            {
                if (type.TypeParameters.Any(parameter => parameter.Name == "dynamic"))
                {
                    return true;
                }
            }

            INamespaceSymbol scope = compilation.GetCompilationNamespace(subject.ContainingNamespace);

            for (; scope != default; scope = scope.ContainingNamespace)
            {
                bool hasDynamicType = scope
                    .GetTypeMembers("dynamic", 0)
                    .Any(type => compilation.IsSymbolAccessibleWithin(type, compilation.Assembly));

                if (hasDynamicType)
                {
                    return true;
                }
            }

            return false;
        }
    }
}