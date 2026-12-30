namespace Fluentify
{
    using System;
    using System.Linq;
    using System.Text;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.Text;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Fluentify.InternalExtensionsGenerator_Resources;

    /// <summary>
    /// Generates the null guard and the marker used to identify fluent updates.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class InternalExtensionsGenerator
        : IIncrementalGenerator
    {
        internal const string PositionalParameters = nameof(PositionalParameters);

        /// <summary>
        /// The source code that will be output by the generator.
        /// </summary>
        internal static readonly string Source = CreateSource();

        /// <inheritdoc/>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            _ = context.MustNotBeDefault(message: InitializeContextRequired);

            context.RegisterPostInitializationOutput(Generate);
        }

        internal static string GetPositionalSignature(IMethodSymbol constructor, bool includeModifiers = true)
        {
            return string.Join(",", constructor.Parameters.Select(parameter =>
                includeModifiers && parameter.RefKind != RefKind.None ? $"{parameter.RefKind} {parameter.Name}" : parameter.Name));
        }

        private static string CreateSource()
        {
            string message = SymbolDisplay.FormatLiteral(ThrowIfNullArgumentRequired, quote: true);
            Snippet nullCheck = Snippet
                .From(Configuration.Options, $"throw new global::System.ArgumentNullException(paramName, {message});")
                .Block(Configuration.Options, "if (subject == null)");

            Symbol subject = (Qualification)"T";
            Declaration declaration = ((Declaration)"ThrowIfNull").WithArguments(Generic.Undefined.Named("T"));
            Method method = Method.Undefined
                .Named(declaration)
                .WithExtensibility(Modifiers.Static)
                .Accepts(parameter => parameter
                    .Named("Subject")
                    .OfType(subject)
                    .WithModifier(Parameter.Modes.This))
                .Accepts(parameter => parameter
                    .Named("ParamName")
                    .OfType(typeof(string)))
                .Returns(Result.Void)
                .WithBody(nullCheck);

            var extensions = Class.Undefined
                .Named("Extensions")
                .WithScope(Scopes.Internal)
                .IsPartial(false)
                .IsStatic(true)
                .WithMethods(method)
                .ToSnippet(Configuration.Options);
            Property parameters = Property.Undefined
                .Named(PositionalParameters)
                .OfType(typeof(string))
                .WithBehaviours(accessors => accessors.WithSet(setter => setter.WithMode(Property.Methods.Setter.Modes.Set)));
            var marker = AttributeGenerator
                .CreateDeclaration("FluentUpdate", AttributeTargets.Method)
                .WithProperties(parameters)
                .ToSnippet(Configuration.Options);

            return Snippet.Blank
                .Combine(Configuration.Options, extensions, marker)
                .Block(Configuration.Options, "namespace Fluentify.Internal");
        }

        private static void Generate(IncrementalGeneratorPostInitializationContext context)
        {
            var text = SourceText.From(Source, Encoding.UTF8);

            context.AddSource("Fluentify.Internal.Extensions.g.cs", text);
        }
    }
}