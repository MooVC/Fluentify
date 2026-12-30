namespace Fluentify.FluentifyCodeFixProviderTests;

using System.Collections.Immutable;
using Fluentify.CodeFixes;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using static Fluentify.CodeFixes.VerifiedFixAllProvider_Resources;

public sealed class WhenCodeActionsAreVerified
{
    [Test]
    public async Task GivenNoFixAllContextThenArgumentNullExceptionIsThrown()
    {
        // Arrange
        FixAllProvider provider = new FluentifyCodeFixProvider().GetFixAllProvider();

        // Act
        Func<Task> act = () => provider.GetFixAsync(default!);

        // Assert
        ArgumentNullException exception = await act.ShouldThrowAsync<ArgumentNullException>();
        exception.ParamName.ShouldBe("fixAllContext");
        exception.Message.ShouldStartWith(GetFixContextRequired);
    }

    [Test]
    [Arguments("string", false)]
    [Arguments("object", false)]
    [Arguments("int", true)]
    public async Task GivenACallerInAnotherProjectThenAddingFluentifyPreservesItsExtensionBinding(string parameter, bool safe)
    {
        // Arrange
        const string Model = """
            using Fluentify;

            namespace Model;

            public sealed class User
            {
                [Descriptor("Named")]
                public string Name { get; set; }
            }
            """;
        string caller = $$"""
            namespace Other
            {
                public static class Extensions
                {
                    public static Model.User Named(this Model.User user, {{parameter}} value) => user;
                }
            }

            namespace Client
            {
                using Model;
                using Other;

                public static class Caller
                {
                    public static User Change(User user) => user.Named({{(safe ? "42" : "\"Sam\"")}});
                }
            }
            """;
        using var workspace = new AdhocWorkspace();
        Document document = await CreateDocumentAsync(workspace, Model);
        Document withCaller = AddDependentProject(document, caller);
        Diagnostic diagnostic = (await GetDescriptorsAsync(withCaller)).ShouldHaveSingleItem();
        var provider = new FluentifyCodeFixProvider();

        // Act
        string?[] actions = await GetActionsAsync(provider, withCaller, diagnostic);

        // Assert
        actions.ShouldContain("RemoveAttribute.FLTFY03");
        actions.Contains("AddFluentifyAttribute").ShouldBe(safe);
    }

    [Test]
    public async Task GivenIndividuallyValidAttributesThatBecomeAmbiguousTogetherThenFixAllIsWithheld()
    {
        // Arrange
        const string Source = """
            using Fluentify;
            using First;
            using Second;

            namespace First
            {
                public sealed class User
                {
                    [Descriptor("Named")]
                    public string Name { get; set; }
                }
            }

            namespace Second
            {
                public sealed class User
                {
                    [Descriptor("Named")]
                    public string Name { get; set; }
                }
            }

            public static class Caller
            {
                public static object Create() => UserExtensions.Named(default, "Sam");
            }
            """;
        const string Key = "AddFluentifyAttribute";
        using var workspace = new AdhocWorkspace();
        Document document = await CreateDocumentAsync(workspace, Source);
        Diagnostic[] diagnostics = await GetDescriptorsAsync(document);
        diagnostics.Length.ShouldBe(2);
        var provider = new FluentifyCodeFixProvider();

        foreach (Diagnostic diagnostic in diagnostics)
        {
            string?[] actions = await GetActionsAsync(provider, document, diagnostic);
            actions.ShouldContain(Key);
        }

        var context = new FixAllContext(document, provider, FixAllScope.Document, Key, ["FLTFY03"], new DiagnosticProvider(diagnostics), default);

        // Act
        CodeAction? batch = await provider
            .GetFixAllProvider()
            .GetFixAsync(context);

        // Assert
        batch.ShouldBeNull();
    }

    private static Document AddDependentProject(Document model, string caller)
    {
        Project project = model.Project.Solution
            .AddProject("Client", "Client", LanguageNames.CSharp)
            .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .AddMetadataReferences(model.Project.MetadataReferences)
            .AddProjectReference(new ProjectReference(model.Project.Id));

        return project
            .AddDocument("Client.cs", SourceText.From(caller))
            .Project.Solution
            .GetDocument(model.Id)
            .ShouldNotBeNull();
    }

    private static async Task<Document> CreateDocumentAsync(AdhocWorkspace workspace, string source)
    {
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        return workspace
            .AddProject("Model", LanguageNames.CSharp)
            .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .AddMetadataReferences(references)
            .AddAnalyzerReference(CodeFixTest<DescriptorAttributeAnalyzer>.CreateGeneratorReference())
            .AddDocument("Model.cs", SourceText.From(source));
    }

    private static async Task<string?[]> GetActionsAsync(FluentifyCodeFixProvider provider, Document document, Diagnostic diagnostic)
    {
        var actions = new List<string?>();
        var context = new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action.EquivalenceKey), default);

        await provider.RegisterCodeFixesAsync(context);

        return actions.ToArray();
    }

    private static async Task<Diagnostic[]> GetDescriptorsAsync(Document document)
    {
        Compilation? compilation = await document.Project.GetCompilationAsync();
        ImmutableArray<Diagnostic> diagnostics = await compilation
            .ShouldNotBeNull()
            .WithAnalyzers([new DescriptorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return diagnostics
            .Where(diagnostic => diagnostic.Id is "FLTFY03" or "FLTFY04")
            .ToArray();
    }

    private sealed class DiagnosticProvider(Diagnostic[] diagnostics) : FixAllContext.DiagnosticProvider
    {
        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken)
        {
            return Task.FromResult(diagnostics.AsEnumerable());
        }

        public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken)
        {
            return Task.FromResult(diagnostics.AsEnumerable());
        }

        public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken)
        {
            return Task.FromResult(Enumerable.Empty<Diagnostic>());
        }
    }
}