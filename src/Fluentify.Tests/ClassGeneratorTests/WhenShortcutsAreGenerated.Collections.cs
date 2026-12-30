namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    public async Task GivenAClosedGenericThenTheParameterUsesTheConcreteTypeAndTheOriginalDescriptor()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Entry<T>
            {
                public T Value { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("AddFlag", Parameters = new[] { nameof(Entry<bool>.Value) })]
                public Entry<bool>[] Flags { get; set; }

                public Settings Enable() => this.AddFlag(true);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("AddFlag")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem()
            .Parameters[1].Type.SpecialType.ShouldBe(SpecialType.System_Boolean);
    }

    [Test]
    public async Task GivenReservedParameterNamesThenNamedArgumentsRemainUsable()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Entry
            {
                public string Subject { get; set; }
                public string Item { get; set; }
                internal int Class { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("AddEntry", Parameters = new[] { nameof(Entry.Subject), nameof(Entry.Item), nameof(Entry.Class) })]
                public Entry[] Entries { get; set; }

                public Settings Add() => this.AddEntry(subject1: "A", item: "B", @class: 2);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("AddEntry")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem()
            .DeclaredAccessibility.ShouldBe(Accessibility.Internal);
    }

    [Test]
    [Arguments("Products.Line[]")]
    [Arguments("List<Products.Line>")]
    [Arguments("IReadOnlyList<Products.Line>")]
    public async Task GivenCustomDescriptorsThenTheShortcutUsesTheRequestedMemberOrderAndTypes(string collection)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            namespace Products
            {
                [Fluentify]
                public sealed class Line
                {
                    [Descriptor("Coded")]
                    public string Code { get; set; }

                    [Descriptor("HavingQuantity")]
                    public int Quantity { get; set; }
                }
            }

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor("Containing")]
                [Shortcut("AddLine", Parameters = new[] { nameof(Products.Line.Quantity), nameof(Products.Line.Code) })]
                public {{collection}} Lines { get; set; }

                public Settings AddBook() => this.AddLine(2, "BOOK");
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol shortcut = extensions
            .GetMembers("AddLine")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        shortcut.DeclaredAccessibility.ShouldBe(Accessibility.Public);
        shortcut.Parameters.Length.ShouldBe(3);
        shortcut.Parameters[1].Name.ShouldBe("quantity");
        shortcut.Parameters[1].Type.SpecialType.ShouldBe(SpecialType.System_Int32);
        shortcut.Parameters[2].Name.ShouldBe("code");
        shortcut.Parameters[2].Type.SpecialType.ShouldBe(SpecialType.System_String);
        string declaration = (await shortcut.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain("Containing(");
        declaration.ShouldContain("HavingQuantity(");
        declaration.ShouldContain("Coded(");
    }

    [Test]
    public async Task GivenCustomValueTypesThenTheShortcutCanOverloadTheDefaultCollectionUpdate()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public sealed class Name { }
            public sealed class Snippet { }

            [Fluentify]
            public sealed class Metadata
            {
                internal Metadata() { }

                [Descriptor("Named")]
                public Name Name { get; internal set; }

                public Snippet Value { get; internal set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("WithMetadata", Parameters = new[] { nameof(global::Metadata.Name), nameof(global::Metadata.Value) })]
                public Metadata[] Metadata { get; internal set; }

                public Settings Update(Name name, Snippet value) => this
                    .WithMetadata(name, value)
                    .WithMetadata(entry => entry
                        .Named(name)
                        .WithValue(value));
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol shortcut = extensions
            .GetMembers("WithMetadata")
            .OfType<IMethodSymbol>()
            .Single(method => method.Parameters[1].Type.Name == "Name");
        shortcut.DeclaredAccessibility.ShouldBe(Accessibility.Public);
        shortcut.Parameters[2].Type.Name.ShouldBe("Snippet");
    }

    [Test]
    public async Task GivenDistinctParameterListsThenTheShortcutsCanShareTheCollectionDescriptor()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Entry
            {
                public string Key { get; set; }
                public int Value { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor("WithEntry")]
                [Shortcut("WithEntry", Parameters = new[] { nameof(Entry.Key) })]
                [Shortcut("WithEntry", Parameters = new[] { nameof(Entry.Key), nameof(Entry.Value) })]
                public Entry[] Entries { get; set; }

                public Settings Configure() => this
                    .WithEntry("first")
                    .WithEntry("second", 2)
                    .WithEntry(entry => entry.WithKey("third"))
                    .WithEntry(new Entry());
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithEntry")
            .OfType<IMethodSymbol>()
            .Count(method => method.Parameters[1].Type.SpecialType == SpecialType.System_String)
            .ShouldBe(2);
    }
}