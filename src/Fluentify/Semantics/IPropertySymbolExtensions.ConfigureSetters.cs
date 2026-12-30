namespace Fluentify.Semantics
{
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using Fluentify.Semantics.Shortcut;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;

    internal static partial class IPropertySymbolExtensions
    {
        private static void ConfigureSetters(Type type, INamedTypeSymbol subject, string descriptor, Compilation compilation)
        {
            DynamicSetter[] setters = GetInstanceSetters(subject, descriptor)
                .Where(Members.AcceptsOneArgument)
                .Where(method => compilation.IsSymbolAccessibleWithin(method, compilation.Assembly))
                .Where(method => compilation.ClassifyConversion(method.ReturnType, subject).IsImplicit)
                .Where(CanInferSetterArguments)
                .SelectMany(method => GetDynamicSetters(method, compilation))
                .GroupBy(setter => (setter.Generics.Count, setter.ParameterType))
                .Select(group => group.First())
                .ToArray();

            type.UsesDynamicDispatch = setters.Length > 0;

            if (setters.Any(setter => !setter.IsCatchAll))
            {
                type.DynamicSetters = setters;
            }
        }

        private static bool CanInferSetterArguments(IMethodSymbol method)
        {
            ITypeSymbol type = method.Parameters[0].Type;

            if (type.IsRefLikeType || type.TypeKind == TypeKind.Pointer || type.TypeKind == TypeKind.FunctionPointer)
            {
                return false;
            }

            if (!method.IsGenericMethod)
            {
                return true;
            }

            IEnumerable<ISymbol> arguments = type
                .ToDisplayParts()
                .Select(part => part.Symbol);

            return method.TypeParameters.All(parameter => arguments.Contains(parameter, SymbolEqualityComparer.Default));
        }

        private static IEnumerable<DynamicSetter> GetDynamicSetters(IMethodSymbol method, Compilation compilation)
        {
            IParameterSymbol parameter = method.Parameters[0];
            SymbolDisplayFormat format = GetArgumentFormat(compilation);

            yield return GetDynamicSetter(method, parameter.Type, format);

            if (parameter.IsParams && parameter.Type is IArrayTypeSymbol array)
            {
                yield return GetDynamicSetter(method, array.ElementType, format);
            }
        }

        private static DynamicSetter GetDynamicSetter(IMethodSymbol method, ITypeSymbol type, SymbolDisplayFormat format)
        {
            return new DynamicSetter
            {
                Generics = method.TypeParameters
                    .Select(argument => new Generic
                    {
                        Constraints = argument.GetConstraints(),
                        Name = argument.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    })
                    .ToArray(),
                IsCatchAll = type.TypeKind == TypeKind.Dynamic || type.SpecialType == SpecialType.System_Object,
                ParameterType = type.ToDisplayString(format),
            };
        }

        private static IEnumerable<IMethodSymbol> GetInstanceSetters(INamedTypeSymbol subject, string descriptor)
        {
            for (INamedTypeSymbol type = subject; type != default; type = type.BaseType)
            {
                IEnumerable<IMethodSymbol> methods = type
                    .GetMembers(descriptor)
                    .OfType<IMethodSymbol>()
                    .Where(method => method.MethodKind == MethodKind.Ordinary && !method.IsStatic && !method.ReturnsVoid);

                foreach (IMethodSymbol method in methods)
                {
                    yield return method;
                }
            }
        }
    }
}