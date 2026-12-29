namespace Fluentify
{
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using Fluentify.Model;
    using Fluentify.Syntax;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using Microsoft.CodeAnalysis.Text;
    using MooVC.Syntax;
    using static Fluentify.FluentifyGenerator_Resources;

    /// <summary>
    /// Generates extension methods that engineers to rapidly develop rich, expressive, and maintainable Fluent APIs with ease.
    /// </summary>
    /// <typeparam name="T">The type of syntax to which the generator applies.</typeparam>
    public abstract class FluentifyGenerator<T>
        : IIncrementalGenerator
        where T : TypeDeclarationSyntax
    {
        /// <inheritdoc/>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            _ = context.MustNotBeDefault(message: InitializeContextRequired);

            IncrementalValuesProvider<T> records = context
                .SyntaxProvider
                .CreateSyntaxProvider(predicate: IsMatch, transform: Transform)
                .Where(record => !(record is null));

            IncrementalValueProvider<bool> supportsNullableReferenceTypes = context.CompilationProvider
                .Select((compilation, _) => IsNullableReferenceTypesSupported(compilation));

            IncrementalValuesProvider<(Subject Subject, ImmutableArray<Diagnostic> Diagnostics)> subjects = records
                .Combine(context.CompilationProvider)
                .Combine(supportsNullableReferenceTypes)
                .Select((match, cancellationToken) =>
                {
                    ImmutableArray<Diagnostic>.Builder diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
                    Subject subject = match.Left.Left.ToSubject(match.Left.Right, match.Right, cancellationToken, diagnostics.Add);

                    return (Subject: subject, Diagnostics: diagnostics.ToImmutable());
                });

            context.RegisterSourceOutput(subjects, (production, result) =>
            {
                foreach (Diagnostic diagnostic in result.Diagnostics)
                {
                    production.ReportDiagnostic(diagnostic);
                }

                Generate(production, result.Subject);
            });
        }

        private static void AddSource(SourceProductionContext context, Source source, Subject subject)
        {
            Snippet content = source.Content;
            IEnumerable<string> names = subject.Nesting
                .Reverse()
                .Select(parent => parent.Name)
                .Append(source.Hint);

            if (!string.IsNullOrEmpty(subject.Namespace))
            {
                content = content.Block(Configuration.Options, $"namespace {subject.Namespace}");
                names = names.Prepend(subject.Namespace);
            }

            if (subject.SupportsNullableReferenceTypes)
            {
                content = Wrap(content);
            }

            string hint = string.Join(".", names);
            var text = SourceText.From(content.ToString(), Encoding.UTF8);

            context.AddSource($"{hint}.g.cs", text);
        }

        private static bool IsMatch(SyntaxNode node, CancellationToken cancellationToken)
        {
            return node is T type && type.AttributeLists.Count > 0;
        }

        private static T Transform(GeneratorSyntaxContext context, CancellationToken cancellationToken)
        {
            return context.Node as T;
        }

        private static bool IsNullableReferenceTypesSupported(Compilation compilation)
        {
            SyntaxTree syntax = compilation.SyntaxTrees.FirstOrDefault();

            if (syntax is null)
            {
                return false;
            }

            return syntax.Options is CSharpParseOptions options && options.LanguageVersion >= LanguageVersion.CSharp8;
        }

        private static Snippet Wrap(Snippet content)
        {
            var start = Snippet.From(Configuration.Options, "#nullable enable", "#pragma warning disable CS8625");
            var end = Snippet.From(Configuration.Options, "#pragma warning restore CS8625", "#nullable restore");

            return Snippet.Blank.Combine(Configuration.Options, start, content, end);
        }

        private static void Generate(SourceProductionContext context, Subject subject)
        {
            if (subject is null)
            {
                return;
            }

            var navigator = new SubjectNavigator(GenerationServices.Instance);

            foreach (Source source in navigator.Navigate<Source>(subject))
            {
                AddSource(context, source, subject);
            }
        }
    }
}