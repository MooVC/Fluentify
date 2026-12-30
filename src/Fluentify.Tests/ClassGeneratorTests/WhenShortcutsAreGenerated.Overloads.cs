namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    public async Task GivenGenericNamesMatchingTheShortcutParameterAndItemThenTheGeneratedNamesAreUnique()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public string Name { get; set; }
            }

            [Fluentify]
            public sealed class Settings<name, name1, item>
            {
                [Shortcut("Add", Parameters = new[] { nameof(Line.Name) })]
                public Line[] Lines { get; set; }

                public Settings<name, name1, item> Update() => this.Add(name2: "book");
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol shortcut = extensions
            .GetMembers("Add")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        shortcut.Parameters[1].Name.ShouldBe("name2");
    }

    [Test]
    [Arguments("Dictionary<string, string>", LanguageVersion.CSharp7_3)]
    [Arguments("Dictionary<string, string?>?", LanguageVersion.CSharp9)]
    public async Task GivenAParameterMatchingAPrivateDictionarySetterThenTheShortcutIsReportedAndOmitted(string type, LanguageVersion language)
    {
        // Arrange
        const string Attribute = "Shortcut(\"WithData\", Parameters = new[] { nameof(Line.Data) })";
        string nullable = language >= LanguageVersion.CSharp8 ? "#nullable enable" : string.Empty;
        string source = $$"""
            {{nullable}}
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                [SkipAutoInitialization]
                public {{type}} Data { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                public Dictionary<string, string> Data { get; set; }

                [{{Attribute}}]
                public Line[] Lines { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: language);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        IMethodSymbol append = extensions
            .GetMembers("WithData")
            .OfType<IMethodSymbol>()
            .Where(method => method.DeclaredAccessibility == Accessibility.Public)
            .ShouldHaveSingleItem();
        append.Parameters[1].IsParams.ShouldBeTrue();
    }

    [Test]
    public async Task GivenAParameterConvertibleToAPrivateDictionarySetterThenTheShortcutIsCallable()
    {
        // Arrange
        const string Source = """
            using System.Collections.Generic;
            using Fluentify;

            public sealed class DataMap : Dictionary<string, string> { }

            [Fluentify]
            public sealed class Line
            {
                [SkipAutoInitialization]
                public DataMap Data { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                public Dictionary<string, string> Data { get; set; }

                [Shortcut("WithData", Parameters = new[] { nameof(Line.Data) })]
                public Line[] Lines { get; set; }

                public Settings Append(DataMap data) => this.WithData(data);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithData")
            .OfType<IMethodSymbol>()
            .Where(method => method.Parameters[1].Type.Name == "DataMap")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("object[]", "string")]
    [Arguments("long[]", "int")]
    [Arguments("object", "string")]
    [Arguments("long", "int")]
    public async Task GivenAnImplicitConversionToAnExistingUpdateThenTheShortcutCannotRedirectTheCall(string property, string argument)
    {
        // Arrange
        const string Attribute = "Shortcut(\"WithItems\", Parameters = new[] { nameof(Line.Value) })";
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
                public {{property}} Items { get; set; }

                [{{Attribute}}]
                public Line[] Lines { get; set; }

                public Settings Update({{argument}} value) => this.WithItems(value);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        string[] retainedTypes = extensions
            .GetMembers("WithItems")
            .OfType<IMethodSymbol>()
            .Where(method => method.Parameters.Length == 2)
            .Select(method => method.Parameters[1].Type.ToDisplayString())
            .ToArray();
        retainedTypes.ShouldContain(property);
        retainedTypes.ShouldNotContain(argument);
    }

    [Test]
    [Arguments("public void AddLine(IComparable value) { } public void AddLine(ICloneable value) { }")]
    [Arguments("public void AddLine(string value, int a = 0) { } public void AddLine(string value, bool b = true) { }")]
    [Arguments("public void AddLine<T>(T value, int a = 0) where T : class { } public void AddLine<T>(T value, bool b = true) where T : class { }")]
    public async Task GivenAmbiguousInstanceOverloadsThenTheUnreachableShortcutIsReportedAndOmitted(string members)
    {
        // Arrange
        const string Attribute = "Shortcut(\"AddLine\", Parameters = new[] { nameof(Line.Name) })";
        string source = $$"""
            using System;
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public string Name { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                {{members}}

                [{{Attribute}}]
                public Line[] Lines { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        extensions
            .GetMembers("AddLine")
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("public void AddLine(int value) { } public void AddLine(bool value) { }")]
    [Arguments("public void AddLine<T>(T value, int a = 0) where T : struct { } public void AddLine<T>(T value, bool b = true) where T : struct { }")]
    public async Task GivenInapplicableInstanceOverloadsThenTheShortcutRemainsCallable(string members)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public string Name { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                {{members}}

                [Shortcut("AddLine", Parameters = new[] { nameof(Line.Name) })]
                public Line[] Lines { get; set; }

                public Settings Append() => this.AddLine("book");
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("AddLine")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("nameof(Line.Builder)")]
    [Arguments("nameof(Line.Parent), nameof(Line.Builder)")]
    [Arguments("nameof(Line.Builder), nameof(Line.Parent)")]
    public async Task GivenADelegateMatchingTheCollectionBuilderThenTheOriginalLambdaCallRemainsUnambiguous(string parameters)
    {
        // Arrange
        string attribute = $$"""Shortcut("WithLines", Parameters = new[] { {{parameters}} })""";
        string source = $$"""
            using Fluentify;

            public delegate Line Build(Line input);

            [Fluentify]
            public sealed class Line
            {
                public Build Builder { get; set; }
                public Line Parent { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                public Line[] Lines { get; set; }

                public Settings Append() => this.WithLines(line => line);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, attribute);
        extensions
            .GetMembers("WithLines")
            .OfType<IMethodSymbol>()
            .SelectMany(method => method.Parameters)
            .Where(parameter => parameter.Type.Name == "Build")
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GivenMatchingConfiguredAndCollectionDelegatesThenTheLaterShortcutIsOmitted(bool configureFirst)
    {
        // Arrange
        const string Configure = "Shortcut(\"Customize\", true, Configure = nameof(Details))";
        const string Append = "Shortcut(\"Customize\", Parameters = new[] { nameof(Line.Builder) })";
        const string Flag = $"[{Configure}] public bool Enabled {{ get; set; }}";
        const string Collection = $"[{Append}] public Line[] Lines {{ get; set; }}";
        string source = $$"""
            using Fluentify;

            public delegate Line Build(Line input);

            [Fluentify]
            public sealed class Line
            {
                public Build Builder { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                public Line Details { get; set; }

                {{(configureFirst ? Flag : Collection)}}
                {{(configureFirst ? Collection : Flag)}}

                public Settings Update() => this.Customize(line => line);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, configureFirst ? Append : Configure);
        extensions
            .GetMembers("Customize")
            .ShouldHaveSingleItem();
    }

    [Test]
    public async Task GivenADifferentDelegateParameterThenTheShortcutCallsTheCorrectBuilder()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public delegate Line Build(SpecialLine input);
            public sealed class SpecialLine : Line { }

            [Fluentify]
            public class Line
            {
                public Build Builder { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("WithLines", Parameters = new[] { nameof(Line.Builder) })]
                public Line[] Lines { get; set; }

                public Settings Append() => this
                    .WithLines((SpecialLine line) => line)
                    .WithLines((Line line) => line);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithLines")
            .OfType<IMethodSymbol>()
            .Where(method => method.Parameters[1].Type.Name == "Build")
            .ShouldHaveSingleItem();
    }
}