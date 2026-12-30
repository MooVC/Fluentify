namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;

public sealed class WhenShortcutsAreInherited
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAnInheritedNullableShortcutThenACompilerUsingCSharp73CallsTheCustomSetter(bool useProjectReference)
    {
        // Arrange
        const string Library = """
            #nullable enable
            using Fluentify;

            [Fluentify]
            public class Document
            {
                [Descriptor("DescribedAs")]
                [Shortcut("WithoutDescription")]
                public string? Description { get; set; }
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed class Note : Document
            {
                public static Note Update(Note note) => note.DescribedAs("Text").WithoutDescription();
            }
            """;
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation library = Generate("Documents", Library, references, LanguageVersion.CSharp8);
        MetadataReference documents = CreateLibraryReference(library, useProjectReference);

        // Act
        Compilation consumer = Generate("Notes", Consumer, references.Add(documents), LanguageVersion.CSharp7_3);

        // Assert
        INamedTypeSymbol extensions = consumer.GlobalNamespace
            .GetTypeMembers("NoteExtensions")
            .ShouldHaveSingleItem();
        await AssertShortcutAsync(extensions, "WithoutDescription", "DescribedAs(subject, value: default(string))");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenACompiledCollectionShortcutThenTheDerivedTypeRetainsItsDescriptorsAndParameters(bool useProjectReference)
    {
        // Arrange
        const string Library = """
            using Fluentify;

            [Fluentify]
            public sealed class Entry
            {
                [Descriptor("Named")]
                public string Name { get; set; }

                [Descriptor("Assigned")]
                public int Value { get; set; }
            }

            [Fluentify]
            public class Document
            {
                [Descriptor("Containing")]
                [Shortcut("AddEntry", Parameters = new[] { nameof(Entry.Name), nameof(Entry.Value) })]
                public Entry[] Entries { get; set; }
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed class Note : Document
            {
                public static Note Update(Note note) => note.AddEntry(name: "score", value: 10);
            }
            """;
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation library = Generate("Documents", Library, references);
        MetadataReference documents = CreateLibraryReference(library, useProjectReference);

        // Act
        Compilation consumer = Generate("Notes", Consumer, references.Add(documents), LanguageVersion.CSharp7_3);

        // Assert
        IMethodSymbol shortcut = consumer.GlobalNamespace
            .GetTypeMembers("NoteExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("AddEntry")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        shortcut.ReturnType.Name.ShouldBe("Note");
        shortcut.Parameters.Length.ShouldBe(3);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenACompiledBaseClassThenStaticMembersAndStringLiteralsRemainDistinct(bool useProjectReference)
    {
        // Arrange
        const string Library = """
            using System;
            using Fluentify;

            [Fluentify]
            public class Document
            {
                [Shortcut("ClearStatus", nameof(string.Empty))]
                [Shortcut("AsText", "Empty")]
                [Shortcut("AsDraft", "Draft")]
                public string Status { get; set; }

                [Shortcut("Today", nameof(DateTime.Today))]
                public DateTime Start { get; set; }
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed class Note : Document
            {
                public static Note Update(Note note) => note.ClearStatus().AsText().AsDraft().Today();
            }
            """;
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation library = Generate("Documents", Library, references);

        MetadataReference documents = CreateLibraryReference(library, useProjectReference);

        // Act
        Compilation consumer = Generate("Notes", Consumer, references.Add(documents));

        // Assert
        INamedTypeSymbol extensions = consumer.GlobalNamespace
            .GetTypeMembers("NoteExtensions")
            .ShouldHaveSingleItem();
        await AssertShortcutAsync(extensions, "ClearStatus", "string.Empty");
        await AssertShortcutAsync(extensions, "AsText", "\"Empty\"");
        await AssertShortcutAsync(extensions, "AsDraft", "\"Draft\"");
        await AssertShortcutAsync(extensions, "Today", "global::System.DateTime.Today");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenACompiledBaseClassWithOverloadedShortcutsThenEachOverloadKeepsItsOwnValue(bool useProjectReference)
    {
        // Arrange
        const string Library = """
            using Fluentify;

            public sealed class Details { }

            [Fluentify]
            public class Document
            {
                [Shortcut("AsEmpty", "Empty")]
                [Shortcut("AsEmpty", nameof(string.Empty), Configure = nameof(Details))]
                [Shortcut("AsText", "Empty", Configure = nameof(Details))]
                public string Status { get; set; }

                public Details Details { get; set; }
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed class Note : Document
            {
                public static Note Update(Note note) => note
                    .AsEmpty()
                    .AsEmpty(details => details)
                    .AsText(details => details);
            }
            """;
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation library = Generate("Documents", Library, references);
        MetadataReference documents = CreateLibraryReference(library, useProjectReference);

        // Act
        Compilation consumer = Generate("Notes", Consumer, references.Add(documents));

        // Assert
        INamedTypeSymbol extensions = consumer.GlobalNamespace
            .GetTypeMembers("NoteExtensions")
            .ShouldHaveSingleItem();
        await AssertShortcutAsync(extensions, "AsEmpty", "\"Empty\"");
        await AssertShortcutAsync(extensions, "AsEmpty", "string.Empty", parameterCount: 2);
        await AssertShortcutAsync(extensions, "AsText", "\"Empty\"", parameterCount: 2);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenANullableProviderThenAnInheritedBuilderUsesOnlyCSharp73Syntax(bool useProjectReference)
    {
        // Arrange
        const string Library = """
            #nullable enable
            using Fluentify;

            public static class Defaults
            {
                public static string? Status => null;
            }

            public sealed class Details { }

            [Fluentify]
            public class Document
            {
                [Shortcut("Reset", typeof(Defaults), nameof(Defaults.Status), Configure = nameof(Details))]
                public string Status { get; set; } = string.Empty;

                public Details Details { get; set; } = new Details();
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed class Note : Document
            {
                public static Note Update(Note note) => note.Reset(details => details);
            }
            """;
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation library = Generate("Documents", Library, references, LanguageVersion.CSharp8);
        MetadataReference documents = CreateLibraryReference(library, useProjectReference);

        // Act
        Compilation consumer = Generate("Notes", Consumer, references.Add(documents), LanguageVersion.CSharp7_3);

        // Assert
        INamedTypeSymbol extensions = consumer.GlobalNamespace
            .GetTypeMembers("NoteExtensions")
            .ShouldHaveSingleItem();
        await AssertShortcutAsync(extensions, "Reset", "global::Defaults.Status", parameterCount: 2);
        consumer.SyntaxTrees
            .SelectMany(tree => tree
                .GetRoot()
                .DescendantNodes(descendIntoTrivia: true))
            .Where(node => node.IsKind(SyntaxKind.NullableDirectiveTrivia) || node.IsKind(SyntaxKind.SuppressNullableWarningExpression))
            .ShouldBeEmpty();
    }

    private static async Task AssertShortcutAsync(INamedTypeSymbol extensions, string name, string expected, int parameterCount = 1)
    {
        IMethodSymbol method = extensions
            .GetMembers(name)
            .OfType<IMethodSymbol>()
            .Where(candidate => candidate.Parameters.Length == parameterCount)
            .ShouldHaveSingleItem();
        SyntaxNode declaration = await method.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync();
        declaration
            .DescendantNodes()
            .OfType<ExpressionSyntax>()
            .Select(expression => expression.ToString())
            .ShouldContain(expected);
    }

    private static MetadataReference CreateLibraryReference(Compilation library, bool useProjectReference)
    {
        if (useProjectReference)
        {
            return library.ToMetadataReference();
        }

        using var stream = new MemoryStream();
        EmitResult result = library.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    private static Compilation Generate(
        string assemblyName,
        string source,
        ImmutableArray<MetadataReference> references,
        LanguageVersion? language = default)
    {
        var options = new CSharpParseOptions(language ?? Classes.LanguageVersion);
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, options)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [
                new FluentifyAttributeGenerator().AsSourceGenerator(),
                new DescriptorAttributeGenerator().AsSourceGenerator(),
                new ShortcutAttributeGenerator().AsSourceGenerator(),
                new InternalExtensionsGenerator().AsSourceGenerator(),
                new ClassGenerator().AsSourceGenerator(),
            ],
            parseOptions: options);

        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation generated, out ImmutableArray<Diagnostic> diagnostics);
        diagnostics.ShouldBeEmpty();
        generated
            .GetDiagnostics()
            .ShouldBeEmpty();

        return generated;
    }
}