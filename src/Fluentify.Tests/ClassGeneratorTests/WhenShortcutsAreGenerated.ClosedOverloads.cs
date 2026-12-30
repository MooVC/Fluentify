namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("uint", "1U")]
    [Arguments("ulong", "1UL")]
    public async Task GivenAnExactIntegerSetterThenAnUnsignedShortcutRemainsCallable(string type, string literal)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public {{type}} Value { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor("Append")]
                public int Items { get; set; }

                [Shortcut("Append", Parameters = new[] { nameof(Line.Value) })]
                public Line[] Lines { get; set; }

                public Settings Update() => this
                    .Append(1)
                    .Append({{literal}});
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

    [Test]
    public async Task GivenUnrelatedStructArgumentsThenTheShortcutCanShareAGenericCollectionDescriptor()
    {
        // Arrange
        const string Source = """
            using System;
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public Guid Id { get; set; }
                public DateTime Created { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T> where T : struct
            {
                [Descriptor("Append")]
                public T[] Items { get; set; }

                [Shortcut("Append", Parameters = new[] { nameof(Line.Id), nameof(Line.Created) })]
                public Line[] Lines { get; set; }

                public static Settings<int> Update(Settings<int> settings) => settings
                    .Append(1, 2)
                    .Append(Guid.Empty, DateTime.MinValue);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Append")
            .Length.ShouldBe(2);
    }

    [Test]
    [Arguments("T", "string", "where T : System.IComparable<T>", "string", "\"book\"")]
    [Arguments("System.IComparable<T>", "string", "", "string", "\"book\"")]
    [Arguments("System.IComparable<T>", "int", "", "int", "1")]
    [Arguments("int", "T", "", "int", "1")]
    public async Task GivenAClosedParameterMatchingTheElementThenTheShortcutCannotRedirectTheAppend(
        string element,
        string value,
        string constraints,
        string type,
        string argument)
    {
        // Arrange
        const string Attribute = "Shortcut(\"Append\", Parameters = new[] { nameof(Line<T>.Value) })";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line<T>
            {
                public {{value}} Value { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T> {{constraints}}
            {
                [Descriptor("Append")]
                public {{element}}[] Items { get; set; }

                [{{Attribute}}]
                public Line<T>[] Lines { get; set; }

                public static Settings<{{type}}> Update(Settings<{{type}}> settings) => settings.Append({{argument}});
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        extensions
            .GetMembers("Append")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem()
            .Parameters[1].IsParams.ShouldBeTrue();
    }

    [Test]
    [Arguments("int", "nameof(Line.Name)", "null")]
    [Arguments("int?", "nameof(Line.Name), nameof(Line.Value)", "null, null")]
    public async Task GivenNullArgumentsAcceptedByACollectionThenAnAmbiguousShortcutIsOmitted(string element, string members, string arguments)
    {
        // Arrange
        string attribute = $$"""Shortcut("Append", Parameters = new[] { {{members}} })""";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public string Name { get; set; }
                public string Value { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor("Append")]
                public {{element}}[] Items { get; set; }

                [{{attribute}}]
                public Line[] Lines { get; set; }

                public Settings Update() => this.Append({{arguments}});
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, attribute);
        extensions
            .GetMembers("Append")
            .ShouldHaveSingleItem();
    }
}