namespace Fluentify.Syntax
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    internal static partial class TypeDeclarationSyntaxExtensions
    {
        private static readonly SymbolDisplayFormat _nullableParameterFormat = SymbolDisplayFormat.FullyQualifiedFormat
            .WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions
                | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

        private static IReadOnlyList<string> GetConstructorArguments(INamedTypeSymbol type, bool supportsNullableReferenceTypes)
        {
            IMethodSymbol primary = type.InstanceConstructors.FirstOrDefault(constructor =>
                !constructor.Parameters.IsEmpty && constructor.Parameters[0].DeclaringSyntaxReferences
                    .Any(reference => reference.GetSyntax() is ParameterSyntax parameter && parameter.Parent?.Parent is RecordDeclarationSyntax));

            if (primary is null)
            {
                return Array.Empty<string>();
            }

            SymbolDisplayFormat format = supportsNullableReferenceTypes ? _nullableParameterFormat : SymbolDisplayFormat.FullyQualifiedFormat;

            return primary.Parameters
                .Select(parameter => GetArgument(parameter, format))
                .ToArray();
        }

        private static string GetArgument(IParameterSymbol parameter, SymbolDisplayFormat format)
        {
            string type = parameter.Type.ToDisplayString(format);

            if (!parameter.HasExplicitDefaultValue || parameter.ExplicitDefaultValue is null)
            {
                return $"default({type})";
            }

            string literal = ConstantExpression.Format(parameter.ExplicitDefaultValue);

            return literal is null ? $"default({type})" : $"({type})({literal})";
        }
    }
}