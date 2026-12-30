namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;

public sealed class WhenCollectionUpdatesAreGenerated
{
    [Test]
    [Arguments("Including")]
    [Arguments("Containing")]
    public async Task GivenACustomDescriptorThenRenamingAppendPreservesBothCollectionUpdates(string append)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor("{{append}}", Replace = "ReplaceLines", Clear = "ClearLines")]
                public int[] Lines { get; set; }

                public Settings Update() => this
                    .{{append}}(1)
                    .ReplaceLines(2, 3)
                    .ClearLines();
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithLines")
            .ShouldBeEmpty();
        AssertUpdate(extensions, append, acceptsValues: true);
        AssertUpdate(extensions, "ReplaceLines", acceptsValues: true);
        AssertUpdate(extensions, "ClearLines", acceptsValues: false);
    }

    [Test]
    [Arguments("Descriptor", "Lines", false, false)]
    [Arguments("Descriptor(Clear = \"ClearLines\")", "WithLines", true, false)]
    [Arguments("Descriptor(Replace = \"ReplaceLines\")", "WithLines", false, true)]
    public async Task GivenNoExplicitAppendNameThenOnlyTheRequestedUpdatesAreAdded(
        string attribute,
        string append,
        bool clear,
        bool replace)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                public int[] Lines { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        AssertUpdate(extensions, append, acceptsValues: true);
        extensions
            .GetMembers("ClearLines")
            .Length.ShouldBe(clear ? 1 : 0);
        extensions
            .GetMembers("ReplaceLines")
            .Length.ShouldBe(replace ? 1 : 0);
    }

    [Test]
    public async Task GivenAnInheritedGenericCollectionThenTheDerivedUpdatesUseTheClosedElementType()
    {
        // Arrange
        const string Source = """
            using Fluentify;
            using System.Collections.Generic;

            public class Options<T>
            {
                [Descriptor("Including", Replace = "ReplaceLines", Clear = "ClearLines")]
                public IReadOnlyList<T> Lines { get; set; }
            }

            [Fluentify]
            public sealed class Settings : Options<int>
            {
                public Settings Update() => this
                    .ClearLines()
                    .ReplaceLines(1, 2)
                    .Including(3);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        AssertUpdate(extensions, "Including", acceptsValues: true);
        AssertUpdate(extensions, "ReplaceLines", acceptsValues: true);
        AssertUpdate(extensions, "ClearLines", acceptsValues: false);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAConflictWithAReferencedBaseThenTheDiagnosticPointsToTheDerivedType(bool useProjectReference)
    {
        // Arrange
        const string Library = """
            using Fluentify;

            public class Options
            {
                [Descriptor(Replace = "Reset")]
                public int[] Lines { get; set; }
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed class Settings : Options
            {
                [Descriptor("Reset")]
                public int[] Other { get; set; }
            }
            """;
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        var library = CSharpCompilation.Create(
            "Options",
            [CSharpSyntaxTree.ParseText(Library), CSharpSyntaxTree.ParseText(DescriptorAttributeGenerator.Source)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        MetadataReference reference = useProjectReference ? library.ToMetadataReference() : Emit(library);

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Consumer, reference);

        // Assert
        AssertError(diagnostics, Consumer, "Settings");
        AssertUpdate(extensions, "Reset", acceptsValues: true);
        AssertUpdate(extensions, "WithLines", acceptsValues: true);
    }

    [Test]
    public async Task GivenHiddenAndIgnoredCollectionsThenOnlyTheHiddenUpdatesAreGeneratedAndTheyAreInternal()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Ignore]
                [Descriptor(Replace = "ReplaceLines", Clear = "invalid")]
                public int[] History { get; set; }

                [Hide]
                [Descriptor(Replace = "ReplaceLines", Clear = "ClearLines")]
                public int[] Lines { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics
            .ShouldHaveSingleItem()
            .Id.ShouldBe("FLTFY02");
        extensions
            .GetMembers("WithHistory")
            .ShouldBeEmpty();
        AssertUpdate(extensions, "WithLines", acceptsValues: true, Accessibility.Internal);
        AssertUpdate(extensions, "ReplaceLines", acceptsValues: true, Accessibility.Internal);
        AssertUpdate(extensions, "ClearLines", acceptsValues: false, Accessibility.Internal);
    }

    [Test]
    [Arguments("Clear = null")]
    [Arguments("Replace = null")]
    [Arguments("Clear = \"\"")]
    [Arguments("Replace = \"   \"")]
    [Arguments("Clear = \"clearLines\"")]
    [Arguments("Replace = \"Replace_Lines\"")]
    [Arguments("Clear = \"With\"")]
    [Arguments("Replace = \"SettingsExtensions\"")]
    [Arguments("Clear = \"Reset\", Replace = \"Reset\"")]
    [Arguments("Replace = \"Reset\", Clear = \"Reset\"")]
    [Arguments("Replace = \"Including\", Clear = \"Including\"")]
    [Arguments("Clear = \"Including\"")]
    [Arguments("Replace = \"Including\"")]
    public async Task GivenInvalidOptionsThenTheDiagnosticIdentifiesTheDescriptorAndAppendStillWorks(string options)
    {
        // Arrange
        string attribute = $"Descriptor(\"Including\", {options})";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                public int[] Lines { get; set; }

                public Settings Append() => this.Including(1, 2);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, attribute);
        AssertUpdate(extensions, "Including", acceptsValues: true);
        extensions
            .GetMembers("Reset")
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("public int Lines { get; set; }")]
    [Arguments("public int[] Lines { get; }")]
    [Arguments("public int[] Lines { get; private set; }")]
    public async Task GivenAnUnsupportedPropertyThenTheUpdateIsReportedAndOmitted(string property)
    {
        // Arrange
        const string Attribute = "Descriptor(Clear = \"ClearLines\")";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{Attribute}}]
                {{property}}

                public int Value { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, Attribute);
        extensions
            .GetMembers("ClearLines")
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAFactoryOnlyCollectionThenTheFactoryIsNotUsedToReplaceOrClearValues()
    {
        // Arrange
        const string Attribute = "Descriptor(Replace = \"ReplaceLines\", Clear = \"ClearLines\")";
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [AutoInitializeWith(nameof(Shared))]
            public sealed class Lines : List<int>
            {
                private Lines() { }

                public static Lines Shared { get; } = new Lines { 1 };
            }

            [Fluentify]
            public sealed class Settings
            {
                [{{Attribute}}]
                public Lines Lines { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, Attribute);
        diagnostics[0]
            .GetMessage()
            .ShouldContain("parameterless constructor");
        AssertUpdate(extensions, "WithLines", acceptsValues: true);
        extensions
            .GetMembers("ReplaceLines")
            .ShouldBeEmpty();
        extensions
            .GetMembers("ClearLines")
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAReplacementAndClearOnDifferentPropertiesWithTheSameNameThenTheSecondIsRejected()
    {
        // Arrange
        const string Attribute = "Descriptor(Clear = \"Reset\")";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor(Replace = "Reset")]
                public int[] First { get; set; }

                [{{Attribute}}]
                public int[] Second { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, Attribute);
        AssertUpdate(extensions, "Reset", acceptsValues: true);
    }

    [Test]
    [Arguments("Clear", "public void Reset() { }", 0)]
    [Arguments("Replace", "public void Reset(params int[] items) { }", 0)]
    [Arguments("Clear", "[Descriptor(\"Reset\")] public int[] Other { get; set; }", 1)]
    [Arguments("Replace", "[Descriptor(\"Reset\")] public int[] Other { get; set; }", 1)]
    [Arguments("Clear", "[Shortcut(\"Reset\", 0)] public int Value { get; set; }", 1)]
    [Arguments("Replace", "[Shortcut(\"Reset\", 0)] public int Value { get; set; }", 1)]
    public async Task GivenAConflictingMemberThenTheOriginalMemberIsPreserved(string operation, string member, int expected)
    {
        // Arrange
        string attribute = $"Descriptor({operation} = \"Reset\")";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                public int[] Lines { get; set; }

                {{member}}
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, attribute);
        AssertUpdate(extensions, "WithLines", acceptsValues: true);
        extensions
            .GetMembers("Reset")
            .Length.ShouldBe(expected);
    }

    private static void AssertError(ImmutableArray<Diagnostic> diagnostics, string source, string attribute)
    {
        Diagnostic diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FLTFY20");
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
        diagnostic
            .GetMessage()
            .ShouldNotBeEmpty();
        diagnostic.Location.SourceSpan.ShouldBe(new TextSpan(source.IndexOf(attribute, StringComparison.Ordinal), attribute.Length));
    }

    private static void AssertUpdate(
        INamedTypeSymbol extensions,
        string name,
        bool acceptsValues,
        Accessibility accessibility = Accessibility.Public)
    {
        IMethodSymbol method = extensions
            .GetMembers(name)
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        method.IsExtensionMethod.ShouldBeTrue();
        method.DeclaredAccessibility.ShouldBe(accessibility);
        method.ReturnType.Name.ShouldBe("Settings");
        method.Parameters.Length.ShouldBe(acceptsValues ? 2 : 1);
        method
            .GetAttributes()
            .Select(attribute => attribute.AttributeClass?.Name)
            .ShouldContain("FluentUpdateAttribute");

        if (acceptsValues)
        {
            method.Parameters[1].IsParams.ShouldBeTrue();
            method.Parameters[1].Type
                .ToDisplayString()
                .ShouldBe("int[]");
        }
    }

    private static MetadataReference Emit(Compilation library)
    {
        using var stream = new MemoryStream();
        EmitResult result = library.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    private static async Task<(ImmutableArray<Diagnostic> Diagnostics, INamedTypeSymbol Extensions)> GenerateAsync(
        string source,
        params MetadataReference[] dependencies)
    {
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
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