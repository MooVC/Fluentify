namespace Fluentify.Syntax;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static partial class TypeDeclarationSyntaxExtensions
{
    private static readonly SymbolDisplayFormat _nullableParameterFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions
            | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    private static IReadOnlyList<string> GetConstructorArguments(INamedTypeSymbol type, bool supportsNullableReferenceTypes)
    {
        // Only the positional parameters belong in the initializer. Body and inherited properties may also be writable.
        IMethodSymbol? primary = type.InstanceConstructors.FirstOrDefault(constructor =>
            !constructor.Parameters.IsEmpty && constructor.Parameters[0].DeclaringSyntaxReferences
                .Any(reference => reference.GetSyntax() is ParameterSyntax { Parent.Parent: RecordDeclarationSyntax }));

        if (primary is null)
        {
            return [];
        }

        SymbolDisplayFormat format = supportsNullableReferenceTypes ? _nullableParameterFormat : SymbolDisplayFormat.FullyQualifiedFormat;

        return primary.Parameters.Select(parameter => GetArgument(parameter, format)).ToArray();
    }

    private static string GetArgument(IParameterSymbol parameter, SymbolDisplayFormat format)
    {
        string type = parameter.Type.ToDisplayString(format);

        if (!parameter.HasExplicitDefaultValue || parameter.ExplicitDefaultValue is not object value)
        {
            return $"default({type})";
        }

        // Recreate constants from their bound values so aliases and using directives in the source file are unnecessary.
        string? literal = value switch
        {
            string text => SymbolDisplay.FormatLiteral(text, quote: true),
            char character => SymbolDisplay.FormatLiteral(character, quote: true),
            float number when float.IsNaN(number) => "float.NaN",
            float number when float.IsPositiveInfinity(number) => "float.PositiveInfinity",
            float number when float.IsNegativeInfinity(number) => "float.NegativeInfinity",
            double number when double.IsNaN(number) => "double.NaN",
            double number when double.IsPositiveInfinity(number) => "double.PositiveInfinity",
            double number when double.IsNegativeInfinity(number) => "double.NegativeInfinity",
            float number => SyntaxFactory.Literal(number).Text,
            double number => SyntaxFactory.Literal(number).Text,
            decimal number => SyntaxFactory.Literal(number).Text,
            _ => SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false),
        };

        // Preserve the parameter type for enums, nullable values and overloaded constructors.
        return literal is null ? $"default({type})" : $"({type})({literal})";
    }
}