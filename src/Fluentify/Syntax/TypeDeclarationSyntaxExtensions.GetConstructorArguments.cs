namespace Fluentify.Syntax;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static partial class TypeDeclarationSyntaxExtensions
{
    private static readonly SymbolDisplayFormat _nullableParameterFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions
            | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    private static IReadOnlyList<string> GetConstructorArguments(INamedTypeSymbol type, bool supportsNullableReferenceTypes)
    {
        IMethodSymbol? primary = type.InstanceConstructors.FirstOrDefault(constructor =>
            !constructor.Parameters.IsEmpty && constructor.Parameters[0].DeclaringSyntaxReferences
                .Any(reference => reference.GetSyntax() is ParameterSyntax { Parent.Parent: RecordDeclarationSyntax }));

        if (primary is null)
        {
            return [];
        }

        SymbolDisplayFormat format = supportsNullableReferenceTypes ? _nullableParameterFormat : SymbolDisplayFormat.FullyQualifiedFormat;

        return primary.Parameters
            .Select(parameter => GetArgument(parameter, format))
            .ToArray();
    }

    private static string GetArgument(IParameterSymbol parameter, SymbolDisplayFormat format)
    {
        string type = parameter.Type.ToDisplayString(format);

        if (!parameter.HasExplicitDefaultValue || parameter.ExplicitDefaultValue is not object value)
        {
            return $"default({type})";
        }

        string? literal = ConstantExpression.Format(value);

        return literal is null ? $"default({type})" : $"({type})({literal})";
    }
}