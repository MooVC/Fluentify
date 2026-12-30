namespace Fluentify.Syntax
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using Fluentify.Model;
    using Fluentify.Semantics;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using static Fluentify.Syntax.TypeDeclarationSyntaxExtensions_Resources;
    using Type = Fluentify.Model.Type;

    /// <summary>
    /// Provides extensions relating to <see cref="TypeDeclarationSyntax"/>.
    /// </summary>
    internal static partial class TypeDeclarationSyntaxExtensions
    {
        /// <summary>
        /// Maps the required Semantics from the <paramref name="syntax"/>, using the <paramref name="compilation"/>
        /// and places it within an instance of <see cref="Subject"/>.
        ///
        /// The semantics will only be mapped if the <paramref name="syntax"/> is annotated with the Fluentify attribute.
        /// </summary>
        /// <param name="syntax">The syntax for the record to be mapped.</param>
        /// <param name="compilation">Information relating to the compilation, used to obtain the semantic model for <paramref name="syntax"/>.</param>
        /// <param name="supportsNullableReferenceTypes">Whether nullable reference type syntax can be emitted.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> that can be used to cancel the operation.</param>
        /// <param name="reportDiagnostic">Receives diagnostics for invalid shortcuts when generating source.</param>
        /// <returns>
        /// When the <paramref name="syntax"/> is annotated with the Fluentify attribute, the required semantics mapped from <paramref name="syntax"/>
        /// using <paramref name="compilation"/>, otherwise <see langword="null"/>.
        /// </returns>
        public static Subject ToSubject(
            this TypeDeclarationSyntax syntax,
            Compilation compilation,
            bool supportsNullableReferenceTypes,
            CancellationToken cancellationToken,
            Action<Diagnostic> reportDiagnostic = default)
        {
            _ = compilation.MustNotBeNull(message: ToSubjectCompilationRequired);

            if (syntax is null)
            {
                return default;
            }

            SemanticModel model = compilation.GetSemanticModel(syntax.SyntaxTree);
            var type = model.GetDeclaredSymbol(syntax, cancellationToken: cancellationToken) as INamedTypeSymbol;
            SyntaxReference annotation = type?.GetAttribute(FluentifyAttributeGenerator.Name)?.ApplicationSyntaxReference;
            bool declaresFluentify = annotation != default && annotation.SyntaxTree == syntax.SyntaxTree && syntax.Span.Contains(annotation.Span);

            if (!declaresFluentify)
            {
                return default;
            }

            IReadOnlyList<Property> properties = type.GetAllProperties(compilation, cancellationToken, reportDiagnostic);

            if (properties.Count == 0)
            {
                return default;
            }

            return type.ToSubject(compilation, properties, supportsNullableReferenceTypes);
        }

        private static Subject ToSubject(this INamedTypeSymbol type, Compilation compilation, IReadOnlyList<Property> properties, bool supportsNullableReferenceTypes)
        {
            var nesting = new Stack<Nesting>();
            bool hasDefaultConstructor = type.HasAccessibleParameterlessConstructor(compilation);
            bool isPartial = type.IsPartial(nesting);
            IReadOnlyList<Generic> generics = type.GetGenerics();

            string @namespace = type.ContainingNamespace.IsGlobalNamespace
                ? string.Empty
                : type.ContainingNamespace.ToDisplayString();

            return new Subject
            {
                Accessibility = type.DeclaredAccessibility,
                ConstructorArguments = type.IsRecord && isPartial && !hasDefaultConstructor
                    ? GetConstructorArguments(type, supportsNullableReferenceTypes)
                    : Array.Empty<string>(),
                Generics = generics,
                IsPartial = isPartial,
                IsRecord = type.IsRecord,
                Name = type.Name,
                Namespace = @namespace,
                Nesting = nesting.ToArray(),
                PositionalParameters = GetPositionalParameters(type),
                Properties = properties,
                SupportsNullableReferenceTypes = supportsNullableReferenceTypes,
                Type = new Type()
                {
                    IsBuildable = hasDefaultConstructor,
                    Name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                },
            };
        }
    }
}