namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("short", "char", "int")]
    [Arguments("int", "bool", "CellValue")]
    public async Task GivenACommonStructConversionThenTheShortcutCannotRedirectTheAppend(string first, string second, string element)
    {
        // Arrange
        const string Attribute = "Shortcut(\"Append\", Parameters = new[] { nameof(Line.First), nameof(Line.Second) })";
        const string CellValue = """
            public struct CellValue
            {
                public static implicit operator CellValue(int value) => default;
                public static implicit operator CellValue(bool value) => default;
            }
            """;
        string conversion = element == nameof(CellValue) ? CellValue : string.Empty;
        string source = $$"""
            using Fluentify;

            {{conversion}}

            [Fluentify]
            public sealed class Line
            {
                public {{first}} First { get; set; }
                public {{second}} Second { get; set; }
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
                public static Settings<{{element}}> Update(Settings<{{element}}> settings, {{first}} first, {{second}} second) => settings
                    .Append(first, second)
                    .Append(default({{first}}), default({{second}}))
                    .Append(default, default);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        AssertOnlyParamsAppend(extensions);
    }

    [Test]
    [Arguments("int", "int?", "null")]
    [Arguments("long", "int?", "1")]
    [Arguments("System.Guid", "System.Guid?", "default")]
    public async Task GivenANullableArgumentThenTheShortcutCannotMakeAGenericAppendAmbiguous(string element, string property, string argument)
    {
        // Arrange
        const string Attribute = "Shortcut(\"Append\", Parameters = new[] { nameof(Line.Value) })";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public {{property}} Value { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T> where T : struct
            {
                [Descriptor("Append")]
                public T[] Items { get; set; }

                [{{Attribute}}]
                public Line[] Lines { get; set; }

                public static Settings<{{element}}> Update(Settings<{{element}}> settings) => settings
                    .Append(default({{element}}[]))
                    .Append({{argument}});
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        AssertOnlyParamsAppend(extensions);
    }

    private static void AssertOnlyParamsAppend(INamedTypeSymbol extensions)
    {
        IMethodSymbol append = extensions
            .GetMembers("Append")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        append.Parameters[1].IsParams.ShouldBeTrue();
    }
}