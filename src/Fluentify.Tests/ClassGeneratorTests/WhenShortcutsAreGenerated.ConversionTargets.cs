namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("Cell", "Cell", false)]
    [Arguments("Cell<T>", "Cell<string>", false)]
    [Arguments("Cell", "Cell", true)]
    [Arguments("Cell<T>", "Cell<string>", true)]
    public async Task GivenACommonConversionTargetThenTheShortcutCannotRedirectExistingAppends(string declaration, string element, bool external)
    {
        // Arrange
        const string Attribute = "Shortcut(\"Append\", Parameters = new[] { nameof(Line.Number), nameof(Line.Enabled) })";
        string cell = $$"""
            public struct {{declaration}}
            {
                public static implicit operator {{declaration}}(int value) => default;
                public static implicit operator {{declaration}}(bool value) => default;
            }
            """;
        MetadataReference? dependency = external ? await CreateCellLibraryAsync(cell) : default;
        string source = $$"""
            using Fluentify;

            {{(external ? string.Empty : cell)}}

            [Fluentify]
            public sealed class Line
            {
                public int Number { get; set; }
                public bool Enabled { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T> where T : struct
            {
                [Descriptor("Append")]
                public T[] Items { get; set; }

                [{{Attribute}}]
                public Line[] Lines { get; set; }
            }

            public static class Consumer
            {
                public static int CountItems()
                {
                    var settings = new Settings<{{element}}>();
                    var updated = settings.Append(1, true);
                    return updated.Items.Length;
                }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(
            source,
            language: LanguageVersion.CSharp7_3,
            dependency: dependency);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        AssertOnlyParamsAppend(extensions);
    }

    [Test]
    [Arguments("Cell<string>", "")]
    [Arguments("int", "public static implicit operator Cell<T>(bool value) => default;")]
    public async Task GivenNoCommonConversionForTheSubjectThenBothOverloadsRemainCallable(string element, string additionalConversion)
    {
        // Arrange
        string cell = $$"""
            public struct Cell<T>
            {
                public static implicit operator Cell<T>(int value) => default;
                {{additionalConversion}}
            }
            """;
        MetadataReference library = await CreateCellLibraryAsync(cell);
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public int Number { get; set; }
                public bool Enabled { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T> where T : struct
            {
                [Descriptor("Append")]
                public T[] Items { get; set; }

                [Shortcut("Append", Parameters = new[] { nameof(Line.Number), nameof(Line.Enabled) })]
                public Line[] Lines { get; set; }
            }

            namespace Other
            {
                public sealed class Settings<T> { }
            }

            public static class Consumer
            {
                public static Other.Settings<Cell<string>> Unrelated => default;

                public static Settings<{{element}}> Update(Settings<{{element}}> settings) => settings
                    .Append(1, 2)
                    .Append(1, true);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(
            source,
            language: LanguageVersion.CSharp7_3,
            dependency: library);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Append")
            .Length.ShouldBe(2);
    }

    [Test]
    [Arguments("ref struct Packed { }", "struct")]
    [Arguments("struct Packed { public string Text { get; set; } }", "unmanaged")]
    public async Task GivenAnInvalidGenericArgumentThenTheShortcutCanShareTheCollectionDescriptor(string declaration, string constraint)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            public {{declaration}}

            public struct Quantity
            {
                public static implicit operator Packed(Quantity value) => default;
            }

            public struct Discount
            {
                public static implicit operator Packed(Discount value) => default;
            }

            [Fluentify]
            public sealed class Line
            {
                public Quantity Count { get; set; }
                public Discount Off { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T> where T : {{constraint}}
            {
                [Descriptor("Append")]
                public T[] Items { get; set; }

                [Shortcut("Append", Parameters = new[] { nameof(Line.Count), nameof(Line.Off) })]
                public Line[] Lines { get; set; }
            }

            public static class Consumer
            {
                public static Settings<int> Update(Settings<int> settings, Quantity count, Discount off) => settings
                    .Append(1, 2)
                    .Append(count, off);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Append")
            .Length.ShouldBe(2);
    }

    private static async Task<MetadataReference> CreateCellLibraryAsync(string source)
    {
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        var options = new CSharpParseOptions(LanguageVersion.CSharp7_3);
        var compilation = CSharpCompilation.Create(
            "Cells",
            [CSharpSyntaxTree.ParseText(source, options)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        EmitResult result = compilation.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));

        return MetadataReference.CreateFromImage(stream.ToArray());
    }
}