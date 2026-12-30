namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("T[]", "", "object")]
    [Arguments("T[]", "where T : class", "string")]
    [Arguments("T", "", "object")]
    public async Task GivenAClosedGenericUpdateThenTheShortcutCannotRedirectItsCall(string property, string constraints, string type)
    {
        // Arrange
        const string Attribute = "Shortcut(\"Append\", Parameters = new[] { nameof(Line.Name) })";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public string Name { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T> {{constraints}}
            {
                [Descriptor("Append")]
                public {{property}} Items { get; set; }

                [{{Attribute}}]
                public Line[] Lines { get; set; }

                public static Settings<{{type}}> Update(Settings<{{type}}> settings) => settings.Append("book");
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        extensions
            .GetMembers("Append")
            .OfType<IMethodSymbol>()
            .ShouldNotContain(method => method.Parameters[1].Type.SpecialType == SpecialType.System_String);
    }

    [Test]
    [Arguments("byte[]", "int", "1")]
    [Arguments("short", "int", "1")]
    [Arguments("ulong", "long", "1L")]
    [Arguments("decimal", "double", "1")]
    [Arguments("double", "decimal", "1")]
    [Arguments("decimal[]", "double", "1")]
    [Arguments("string", "int?", "null")]
    [Arguments("int?", "string", "null")]
    public async Task GivenALiteralAcceptedByAnExistingUpdateThenAnAmbiguousOrPreferredShortcutIsOmitted(
        string property,
        string argument,
        string literal)
    {
        // Arrange
        const string Attribute = "Shortcut(\"Append\", Parameters = new[] { nameof(Line.Value) })";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public {{argument}} Value { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor("Append")]
                public {{property}} Items { get; set; }

                [{{Attribute}}]
                public Line[] Lines { get; set; }

                public Settings Update() => this.Append({{literal}});
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        IMethodSymbol retained = extensions
            .GetMembers("Append")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        retained.Parameters[1].Type
            .ToDisplayString()
            .ShouldBe(property);
    }

    [Test]
    [Arguments("T[]", "string", "where T : struct", "1", "\"book\"")]
    [Arguments("T[]", "string", "where T : System.IDisposable", "new System.IO.MemoryStream()", "\"book\"")]
    [Arguments("int", "long", "", "1", "1L")]
    [Arguments("int", "string", "", "1", "\"book\"")]
    public async Task GivenDistinctApplicableArgumentsThenBothUpdatesRemainCallable(
        string property,
        string argument,
        string constraints,
        string original,
        string appended)
    {
        // Arrange
        string type = constraints.Contains("IDisposable", StringComparison.Ordinal) ? "System.IO.MemoryStream" : "int";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public {{argument}} Value { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T> {{constraints}}
            {
                [Descriptor("Append")]
                public {{property}} Items { get; set; }

                [Shortcut("Append", Parameters = new[] { nameof(Line.Value) })]
                public Line[] Lines { get; set; }

                public static Settings<{{type}}> Update(Settings<{{type}}> settings) => settings
                    .Append({{original}})
                    .Append({{appended}});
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
}