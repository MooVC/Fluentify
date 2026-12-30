namespace Fluentify.Semantics
{
    using System.Collections.Immutable;
    using System.Linq;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;

    internal static partial class IPropertySymbolExtensions
    {
        private static void ConfigureDynamic(Type type, INamedTypeSymbol subject, string descriptor, Compilation compilation)
        {
            if (!ShadowsDynamic(subject, compilation))
            {
                ConfigureSetters(type, subject, descriptor, compilation);
            }
        }

        private static ITypeSymbol GetDisplayedType(ITypeSymbol type, INamedTypeSymbol subject, Compilation compilation)
        {
            return ContainsDynamic(type) && ShadowsDynamic(subject, compilation)
                ? UseRuntimeType(type, compilation)
                : type;
        }

        private static bool ContainsDynamic(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol array)
            {
                return ContainsDynamic(array.ElementType);
            }

            return type.TypeKind == TypeKind.Dynamic
                || (type is INamedTypeSymbol named && named.TypeArguments.Any(ContainsDynamic));
        }

        private static ITypeSymbol UseRuntimeType(ITypeSymbol type, Compilation compilation)
        {
            if (type is IArrayTypeSymbol array)
            {
                ITypeSymbol element = UseRuntimeType(array.ElementType, compilation);

                return compilation
                    .CreateArrayTypeSymbol(element, array.Rank, element.NullableAnnotation)
                    .WithNullableAnnotation(array.NullableAnnotation);
            }

            if (type is INamedTypeSymbol named && named.IsGenericType)
            {
                return UseRuntimeArguments(named, compilation);
            }

            if (type.TypeKind != TypeKind.Dynamic)
            {
                return type;
            }

            return compilation
                .GetSpecialType(SpecialType.System_Object)
                .WithNullableAnnotation(type.NullableAnnotation);
        }

        private static ITypeSymbol UseRuntimeArguments(INamedTypeSymbol type, Compilation compilation)
        {
            if (type.IsTupleType)
            {
                var elements = type.TupleElements
                    .Select(element => UseRuntimeType(element.Type, compilation))
                    .ToImmutableArray();
                var names = type.TupleElements
                    .Select(element => element.IsExplicitlyNamedTupleElement ? element.Name : default)
                    .ToImmutableArray();

                return compilation.CreateTupleTypeSymbol(elements, names);
            }

            ITypeSymbol[] arguments = type.TypeArguments
                .Select(argument => UseRuntimeType(argument, compilation))
                .ToArray();

            return type.ConstructedFrom
                .Construct(arguments)
                .WithNullableAnnotation(type.NullableAnnotation);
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