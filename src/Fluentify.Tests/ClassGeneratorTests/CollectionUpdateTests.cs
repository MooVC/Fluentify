namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

internal static class CollectionUpdateTests
{
    internal static void AssertError(ImmutableArray<Diagnostic> diagnostics, string source, string attribute)
    {
        Diagnostic diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FLTFY20");
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
        diagnostic
            .GetMessage()
            .ShouldNotBeEmpty();
        diagnostic.Location.SourceSpan.ShouldBe(new TextSpan(source.IndexOf(attribute, StringComparison.Ordinal), attribute.Length));
    }

    internal static Task<(ImmutableArray<Diagnostic> Diagnostics, INamedTypeSymbol Extensions)> GenerateAsync(
        string source,
        params MetadataReference[] dependencies)
    {
        return GenerateAsync(Classes.ReferenceAssemblies, source, dependencies);
    }

    internal static async Task<(ImmutableArray<Diagnostic> Diagnostics, INamedTypeSymbol Extensions)> GenerateAsync(
        ReferenceAssemblies assemblies,
        string source,
        params MetadataReference[] dependencies)
    {
        ImmutableArray<MetadataReference> references = await assemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        var options = new CSharpParseOptions(LanguageVersion.CSharp7_3);
        var compilation = CSharpCompilation.Create(
            "CollectionUpdates",
            [CSharpSyntaxTree.ParseText(source, options)],
            references.AddRange(dependencies),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [
                new AutoInitializeWithAttributeGenerator().AsSourceGenerator(),
                new DescriptorAttributeGenerator().AsSourceGenerator(),
                new FluentifyAttributeGenerator().AsSourceGenerator(),
                new HideAttributeGenerator().AsSourceGenerator(),
                new IgnoreAttributeGenerator().AsSourceGenerator(),
                new ShortcutAttributeGenerator().AsSourceGenerator(),
                new InternalExtensionsGenerator().AsSourceGenerator(),
                new ClassGenerator().AsSourceGenerator(),
            ],
            parseOptions: options);

        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation generated, out ImmutableArray<Diagnostic> generatorDiagnostics);
        generatorDiagnostics.ShouldBeEmpty();
        generated
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();
        ImmutableArray<Diagnostic> diagnostics = await generated
            .WithAnalyzers([new DescriptorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();
        INamedTypeSymbol extensions = generated.GlobalNamespace
            .GetTypeMembers("SettingsExtensions")
            .ShouldHaveSingleItem();

        return (diagnostics, extensions);
    }
}