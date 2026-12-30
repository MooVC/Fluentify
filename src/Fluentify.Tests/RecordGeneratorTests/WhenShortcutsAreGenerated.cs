namespace Fluentify.RecordGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    public async Task GivenADynamicPropertyThenAllBuilderOverloadsKeepTheirPublicParameterTypes()
    {
        // Arrange
        const string Source = """
            #nullable enable
            using Fluentify;

            [Fluentify]
            public partial record Note(dynamic Content)
            {
                public static Note Update() => new Note()
                    .WithContent("text")
                    .WithContent(value => value)
                    .WithContent("other", value => value);
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation generated = Generate("DynamicNotes", Source, references);

        // Assert
        IMethodSymbol[] updates = generated.GlobalNamespace
            .GetTypeMembers("NoteExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("WithContent")
            .OfType<IMethodSymbol>()
            .ToArray();
        updates.Length.ShouldBe(3);
        updates
            .Count(method => method.Parameters[1].Type.TypeKind == TypeKind.Dynamic)
            .ShouldBe(2);
        updates
            .Select(method => method.Parameters[^1].Type)
            .OfType<INamedTypeSymbol>()
            .Count(builder => builder.TypeArguments.All(argument => argument.TypeKind == TypeKind.Dynamic))
            .ShouldBe(2);
    }

    [Test]
    public async Task GivenANullablePositionalParameterThenClearingUsesItsCustomDescriptor()
    {
        // Arrange
        const string Source = """
            #nullable enable
            using Fluentify;

            [Fluentify]
            public partial record Note([Descriptor("DescribedAs"), Shortcut("WithoutDescription")] string? Description)
            {
                public static Note Reset(Note note) => note.DescribedAs("Text").WithoutDescription();
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation generated = Generate("Notes", Source, references);

        // Assert
        IMethodSymbol shortcut = generated.GlobalNamespace
            .GetTypeMembers("NoteExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("WithoutDescription")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        SyntaxNode declaration = await shortcut.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync();
        declaration
            .ToString()
            .ShouldContain("return DescribedAs(subject, value: default(string));");
    }

    [Test]
    public async Task GivenAnInheritedPropertyThenOnlyThePositionalParameterSuppliesItsShortcut()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public record Person(string Name);

            [Fluentify]
            public partial record User([Shortcut("Anon", "anon")] string Name) : Person(Name)
            {
                public User([Shortcut("Secondary", "other")] string Name, int suffix)
                    : this(Name + suffix)
                {
                }

                public static User Anonymize(User user) => user.Anon();
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation library = Generate("RecordShortcuts", Source, references);
        using var stream = new MemoryStream();
        EmitResult result = library.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public partial record Member(string Name) : User(Name)
            {
                public static Member Change(Member member) => member.Anon();
            }
            """;
        Compilation consumer = Generate("Consumer", Consumer, references.Add(MetadataReference.CreateFromImage(stream.ToArray())));

        // Assert
        AssertShortcuts(library, "UserExtensions");
        AssertShortcuts(consumer, "MemberExtensions");
    }

    private static void AssertShortcuts(Compilation compilation, string name)
    {
        INamedTypeSymbol extensions = compilation.GlobalNamespace
            .GetTypeMembers(name)
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("Anon")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("Secondary")
            .ShouldBeEmpty();
    }

    private static Compilation Generate(
        string name,
        string source,
        ImmutableArray<MetadataReference> references,
        LanguageVersion? language = default)
    {
        var options = new CSharpParseOptions(language ?? Records.LanguageVersion);
        var compilation = CSharpCompilation.Create(
            name,
            [CSharpSyntaxTree.ParseText(source, options)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [
                new DescriptorAttributeGenerator().AsSourceGenerator(),
                new FluentifyAttributeGenerator().AsSourceGenerator(),
                new ShortcutAttributeGenerator().AsSourceGenerator(),
                new HideAttributeGenerator().AsSourceGenerator(),
                new IgnoreAttributeGenerator().AsSourceGenerator(),
                new InternalExtensionsGenerator().AsSourceGenerator(),
                new RecordGenerator().AsSourceGenerator(),
            ],
            parseOptions: options);

        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation generated, out ImmutableArray<Diagnostic> diagnostics);
        diagnostics.ShouldBeEmpty();
        generated
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();

        return generated;
    }
}