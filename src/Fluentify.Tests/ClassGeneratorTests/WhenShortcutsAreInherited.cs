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

        MetadataReference documents = useProjectReference ? library.ToMetadataReference() : Emit(library);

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

    private static async Task AssertShortcutAsync(INamedTypeSymbol extensions, string name, string expected)
    {
        ISymbol method = extensions
            .GetMembers(name)
            .ShouldHaveSingleItem();
        SyntaxNode declaration = await method.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync();
        ReturnStatementSyntax statement = declaration
            .DescendantNodes()
            .OfType<ReturnStatementSyntax>()
            .ShouldHaveSingleItem();
        statement
            .ToString()
            .ShouldContain(expected);
    }

    private static MetadataReference Emit(Compilation library)
    {
        // A PE reference retains attribute values, but loses the original nameof expressions.
        using var stream = new MemoryStream();
        EmitResult result = library.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    private static Compilation Generate(string assemblyName, string source, ImmutableArray<MetadataReference> references)
    {
        var options = new CSharpParseOptions(Classes.LanguageVersion);
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, options)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [
                new FluentifyAttributeGenerator().AsSourceGenerator(),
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