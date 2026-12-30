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

public sealed class WhenTheResultIsIgnored
{
    private const string Assign = "AssignFluentResult";
    private const string Discard = "DiscardFluentResult";

    [Test]
    public async Task GivenAParameterAndALocalWhenAssigningAllResultsThenEachChainUpdatesItsOwnReceiver()
    {
        // Arrange
        var test = new CodeFixTest<IgnoredReturnValueAnalyzer>
        {
            CodeActionEquivalenceKey = Assign,
            TestCode = GetSource("""
                public static Settings Update(Settings settings)
                {
                    settings.{|FLTFY17:WithCount|}(1);
                    var @event = settings;
                    @event
                        .WithCount(2)
                        .{|FLTFY17:Enable|}();
                    return @event;
                }
                """),
            FixedCode = GetSource("""
                public static Settings Update(Settings settings)
                {
                    settings = settings.WithCount(1);
                    var @event = settings;
                    @event = @event
                        .WithCount(2)
                        .Enable();
                    return @event;
                }
                """),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    [Arguments(Assign, "settings = ")]
    [Arguments(Discard, "_ = ")]
    public async Task GivenAVoidLambdaThenOnlyTheIgnoredInvocationIsRewritten(string action, string assignment)
    {
        // Arrange
        var test = new CodeFixTest<IgnoredReturnValueAnalyzer>
        {
            CodeActionEquivalenceKey = action,
            TestCode = GetSource("public static Action<Settings> Create() => settings => settings.{|FLTFY17:WithCount|}(1);"),
            FixedCode = GetSource($"public static Action<Settings> Create() => settings => {assignment}settings.WithCount(1);"),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    [Arguments("settings?.WithCount(1)?.")]
    [Arguments("new Settings().")]
    [Arguments("Current.")]
    [Arguments("settings.Copy().")]
    public async Task GivenAnUnsafeAssignmentTargetThenDiscardIsTheFirstActionAndEvaluatesTheReceiverOnce(string receiver)
    {
        // Arrange
        var test = new CodeFixTest<IgnoredReturnValueAnalyzer>
        {
            CodeActionIndex = 0,
            CodeActionEquivalenceKey = Discard,
            TestCode = GetSource($"public static void Update(Settings settings) => {receiver}{{|FLTFY17:Enable|}}();"),
            FixedCode = GetSource($"public static void Update(Settings settings) => _ = {receiver}Enable();"),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenADiscardThenTheChangedDocumentCompilesWithoutReparsing()
    {
        // Arrange
        using var workspace = new AdhocWorkspace();
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        string source = GetSource("public static void Update(Settings settings) => settings.Enable();");
        Document document = workspace
            .AddProject("Example", LanguageNames.CSharp)
            .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .AddMetadataReferences(references)
            .AddAnalyzerReference(CodeFixTest<IgnoredReturnValueAnalyzer>.CreateGeneratorReference())
            .AddDocument("Example.cs", SourceText.From(source));
        Compilation? compilation = await document.Project.GetCompilationAsync();
        ImmutableArray<Diagnostic> diagnostics = await compilation
            .ShouldNotBeNull()
            .WithAnalyzers([new IgnoredReturnValueAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();
        var actions = new List<CodeAction>();
        var context = new CodeFixContext(document, diagnostics.ShouldHaveSingleItem(), (action, _) => actions.Add(action), default);
        var provider = new FluentifyCodeFixProvider();

        // Act
        await provider.RegisterCodeFixesAsync(context);
        CodeAction discard = actions.Single(action => action.EquivalenceKey == Discard);
        ImmutableArray<CodeActionOperation> operations = await discard.GetOperationsAsync(default);
        Document? updated = operations
            .OfType<ApplyChangesOperation>()
            .ShouldHaveSingleItem()
            .ChangedSolution
            .GetDocument(document.Id);
        SemanticModel? model = await updated
            .ShouldNotBeNull()
            .GetSemanticModelAsync();

        // Assert
        model
            .ShouldNotBeNull()
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAStaticCallThenDiscardPreservesTheArguments()
    {
        // Arrange
        var test = new CodeFixTest<IgnoredReturnValueAnalyzer>
        {
            CodeActionIndex = 0,
            CodeActionEquivalenceKey = Discard,
            TestCode = GetSource("public static void Update(Settings settings) => SettingsExtensions.{|FLTFY17:WithCount|}(settings, 1);"),
            FixedCode = GetSource("public static void Update(Settings settings) => _ = SettingsExtensions.WithCount(settings, 1);"),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    [Arguments("public static void Update(in Settings settings, Settings _) => settings.{|FLTFY17:Enable|}();")]
    [Arguments("public static System.Linq.Expressions.Expression<Action<Settings>> Create() => settings => settings.{|FLTFY17:Enable|}();")]
    public async Task GivenNeitherAssignmentNorDiscardIsSafeThenNoActionIsOffered(string method)
    {
        // Arrange
        string source = GetSource(method);
        var test = new CodeFixTest<IgnoredReturnValueAnalyzer>
        {
            TestCode = source,
            FixedCode = source,
            NumberOfIncrementalIterations = 0,
        };

        // Act & Assert
        await test.RunAsync();
    }

    private static string GetSource(string method)
    {
        return $$"""
            using System;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                public int Count { get; set; }

                [Shortcut("Enable", true)]
                public bool IsEnabled { get; set; }

                public Settings Copy() => new Settings();
            }

            public static class Example
            {
                public static Settings Current => new Settings();

                {{method.ReplaceLineEndings(Environment.NewLine + "    ")}}
            }
            """;
    }
}