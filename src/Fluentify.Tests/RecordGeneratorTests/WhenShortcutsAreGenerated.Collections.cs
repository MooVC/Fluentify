namespace Fluentify.RecordGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    public async Task GivenAPositionalCollectionThenTheShortcutPreservesNullableElementParameters()
    {
        // Arrange
        const string Source = """
            #nullable enable
            using Fluentify;

            [Fluentify]
            public sealed partial record Line([Descriptor("Annotated")] string? Comment);

            [Fluentify]
            public sealed record Order(
                [Descriptor("Containing")]
                [Shortcut("AddLine", Parameters = new[] { nameof(Line.Comment) })] Line[] Lines)
            {
                public Order AddBlankLine() => this.AddLine(default);
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation compilation = Generate("RecordCollectionShortcuts", Source, references);

        // Assert
        IMethodSymbol shortcut = compilation.GlobalNamespace
            .GetTypeMembers("OrderExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("AddLine")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        shortcut.Parameters.Length.ShouldBe(2);
        shortcut.Parameters[1].Name.ShouldBe("comment");
        shortcut.Parameters[1].NullableAnnotation.ShouldBe(NullableAnnotation.Annotated);
        string declaration = (await shortcut.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain("Containing(");
        declaration.ShouldContain("Annotated(");
    }
}