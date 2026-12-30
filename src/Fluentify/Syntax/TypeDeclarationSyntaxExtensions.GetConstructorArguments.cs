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
            IMethodSymbol primary = GetPrimaryConstructor(type);

            if (primary is null)
            {
                return Array.Empty<string>();
            }

            SymbolDisplayFormat format = supportsNullableReferenceTypes ? _nullableParameterFormat : SymbolDisplayFormat.FullyQualifiedFormat;

            return primary.Parameters
                .Select(parameter => GetArgument(parameter, format))
                .ToArray();
        }

        private static IMethodSymbol GetPrimaryConstructor(INamedTypeSymbol type)
        {
            return type.InstanceConstructors.FirstOrDefault(constructor =>
                !constructor.Parameters.IsEmpty && constructor.Parameters[0].DeclaringSyntaxReferences
                    .Any(reference => reference.GetSyntax() is ParameterSyntax parameter && parameter.Parent?.Parent is RecordDeclarationSyntax));
        }

        private static string GetPositionalParameters(INamedTypeSymbol type)
        {
            if (!type.IsRecord)
            {
                return default;
            }

            IMethodSymbol primary = GetPrimaryConstructor(type);
            bool hasModifiers = primary != default && primary.Parameters.Any(parameter => parameter.RefKind != RefKind.None);
            bool hasCustomDeconstruction = type
                .GetMembers("Deconstruct")
                .OfType<IMethodSymbol>()
                .Any(method => !method.IsImplicitlyDeclared);

            if (!hasCustomDeconstruction && !hasModifiers)
            {
                return default;
            }

            return primary == default ? string.Empty : GetConstructorSignature(primary);
        }

        private static string GetConstructorSignature(IMethodSymbol primary)
        {
            string names = InternalExtensionsGenerator.GetPositionalSignature(primary);
            bool ambiguous = primary.ContainingType.InstanceConstructors
                .Where(candidate => !SymbolEqualityComparer.Default.Equals(candidate, primary))
                .Any(candidate => InternalExtensionsGenerator.GetPositionalSignature(candidate) == names);

            return ambiguous ? primary.GetDocumentationCommentId() ?? names : names;
        }

        private static string GetArgument(IParameterSymbol parameter, SymbolDisplayFormat format)
        {
            string type = parameter.Type.TypeKind == TypeKind.Dynamic ? "object" : parameter.Type.ToDisplayString(format);

            if (!parameter.HasExplicitDefaultValue || parameter.ExplicitDefaultValue is null)
            {
                return $"default({type})";
            }

            string literal = ConstantExpression.Format(parameter.ExplicitDefaultValue);

            return literal is null ? $"default({type})" : $"({type})({literal})";
        }
    }
}