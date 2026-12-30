namespace Fluentify.RecordGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    public async Task GivenAnInheritedCollectionThenTheNearestPositionalDescriptorControlsUpdates()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public partial record Catalog([Descriptor("Add", Clear = "Empty")] int[] Lines);

            [Fluentify]
            public partial record Order(
                [Descriptor("Include", Replace = "ReplaceLines", Clear = "ClearLines")] int[] Lines) : Catalog(Lines)
            {
                public Order([Descriptor("Unexpected", Clear = "RemoveAll")] int[] Lines, int count) : this(Lines) { }
            }

            [Fluentify]
            public sealed partial record Delivery(int[] Lines) : Order(Lines)
            {
                public Delivery Update() => this.Include(1).ReplaceLines(2).ClearLines();
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation compilation = Generate("InheritedCollections", Source, references);

        // Assert
        INamedTypeSymbol extensions = compilation.GlobalNamespace
            .GetTypeMembers("DeliveryExtensions")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("ClearLines")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("Empty")
            .ShouldBeEmpty();
        extensions
            .GetMembers("RemoveAll")
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAnInheritedDictionaryThenTheDerivedParameterCanSpecifyHiddenKeyOperations()
    {
        // Arrange
        const string Source = """
            using System.Collections.Generic;
            using Fluentify;

            public record Base(Dictionary<string, int> Headers);

            [Fluentify]
            public sealed partial record Request(
                [Hide, Descriptor("HeadersFrom", Set = "Put", Remove = "Drop")] Dictionary<string, int> Headers) : Base(Headers)
            {
                public Request Update() => this.HeadersFrom(Headers).Put("A", 1).Drop("A");
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation compilation = Generate("InheritedDictionary", Source, references);

        // Assert
        INamedTypeSymbol extensions = compilation.GlobalNamespace
            .GetTypeMembers("RequestExtensions")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("Put")
            .ShouldHaveSingleItem()
            .DeclaredAccessibility.ShouldBe(Accessibility.Internal);
        extensions
            .GetMembers("Drop")
            .ShouldHaveSingleItem()
            .DeclaredAccessibility.ShouldBe(Accessibility.Internal);
    }

    [Test]
    public async Task GivenAnInheritedNullablePropertyThenBothShortcutsUseTheDerivedDescriptor()
    {
        // Arrange
        const string Source = """
            #nullable enable
            using Fluentify;

            public record Item(string? Name);

            [Fluentify]
            public sealed partial record Line([Descriptor("Named"), Shortcut("WithoutName")] string? Name) : Item(Name)
            {
                public Line Reset() => this.Named("A").WithoutName();
            }

            [Fluentify]
            public sealed record Order([Shortcut("Add", Parameters = new[] { nameof(Line.Name) })] Line[] Lines)
            {
                public Order Update() => this.Add("B");
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation compilation = Generate("InheritedShortcuts", Source, references);

        // Assert
        foreach ((string type, string method) in new[] { ("LineExtensions", "WithoutName"), ("OrderExtensions", "Add") })
        {
            IMethodSymbol shortcut = compilation.GlobalNamespace
                .GetTypeMembers(type)
                .ShouldHaveSingleItem()
                .GetMembers(method)
                .OfType<IMethodSymbol>()
                .ShouldHaveSingleItem();
            SyntaxNode declaration = await shortcut.DeclaringSyntaxReferences
                .Single()
                .GetSyntaxAsync();
            declaration
                .ToString()
                .ShouldContain("Named(");
        }
    }

    [Test]
    [Arguments("Clear")]
    [Arguments("Remove")]
    [Arguments("Replace")]
    [Arguments("Set")]
    public async Task GivenAnInvalidOptionOnAnInheritedScalarThenTheDiagnosticIdentifiesTheDerivedParameter(string option)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            public record Base(string Name);

            [Fluentify]
            public sealed partial record Derived([Descriptor({{option}} = "Update")] string Name) : Base(Name);
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation compilation = Generate("InvalidInheritedOptions", source, references);

        // Act
        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers([new DescriptorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        // Assert
        Diagnostic diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FLTFY20");
        diagnostic.Location.SourceSpan.Start.ShouldBe(source.IndexOf("Descriptor(", StringComparison.Ordinal));
    }

    [Test]
    [Arguments("[Descriptor(\"Change\")] string Name, [Descriptor(\"Change\")] string Text")]
    [Arguments("[Descriptor(\"Change\")] string Text, [Descriptor(\"Change\")] string Name")]
    [Arguments("[Descriptor(\"WithText\")] string Name, string Text")]
    public async Task GivenAConflictingInheritedDescriptorThenTheAnalyzerReportsTheConflictAndGenerationContinues(string parameters)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            public record Base(string Name);

            [Fluentify]
            public sealed partial record Derived({{parameters}}, int Quantity) : Base(Name)
            {
                public Derived Update() => this.WithQuantity(1);
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation compilation = Generate("ConflictingInheritedDescriptors", source, references);

        // Act
        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers([new DescriptorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        // Assert
        Diagnostic diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FLTFY13");
        diagnostic.Location.SourceSpan.Start.ShouldBe(source.LastIndexOf("Descriptor(", StringComparison.Ordinal));
    }

    [Test]
    public async Task GivenAnIgnoredInheritedPropertyThenOnlyTheDisregardedDiagnosticIsRaised()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public record Base(string Name);

            [Fluentify]
            public sealed partial record Derived([Ignore, Descriptor(Set = "Update")] string Name, int Quantity) : Base(Name);
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation compilation = Generate("IgnoredInheritedOptions", Source, references);

        // Act
        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers([new DescriptorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        // Assert
        diagnostics
            .ShouldHaveSingleItem()
            .Id.ShouldBe("FLTFY02");
        compilation.GlobalNamespace
            .GetTypeMembers("DerivedExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("WithName")
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAnInheritedReadOnlyCollectionThenTheDerivedDescriptorIsRejected()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public record Base(int[] Items)
            {
                public int[] Lines { get; } = Items;
            }

            [Fluentify]
            public sealed partial record Derived([Descriptor(Clear = "ClearLines")] int[] Lines) : Base(Lines);
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation compilation = Generate("ReadOnlyInheritedCollection", Source, references);

        // Act
        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers([new DescriptorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        // Assert
        diagnostics
            .ShouldHaveSingleItem()
            .Id.ShouldBe("FLTFY20");
    }
}