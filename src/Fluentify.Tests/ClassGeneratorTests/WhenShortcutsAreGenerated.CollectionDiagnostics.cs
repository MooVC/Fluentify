namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("null")]
    [Arguments("new string[] { }")]
    [Arguments("new string[] { null }")]
    [Arguments("new[] { \"\" }")]
    [Arguments("new[] { \"   \" }")]
    [Arguments("new[] { nameof(Line.Name), \"Missing\" }")]
    [Arguments("new[] { nameof(Line.Name), nameof(Line.Name) }")]
    [Arguments("new[] { nameof(Line.Ignored) }")]
    [Arguments("new[] { nameof(Line.ReadOnly) }")]
    [Arguments("new[] { nameof(Line.Restricted) }")]
    [Arguments("new[] { nameof(Line.Static) }")]
    public async Task GivenInvalidCollectionParametersThenOnlyTheInvalidShortcutIsReportedAndOmitted(string parameters)
    {
        // Arrange
        string attribute = $"Shortcut(\"AddLine\", Parameters = {parameters})";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public string Name { get; set; }

                [Ignore]
                public string Ignored { get; set; }

                public string ReadOnly => Name;
                public string Restricted { get; private set; }
                public static string Static { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                [Shortcut("AddNamedLine", Parameters = new[] { nameof(Line.Name) })]
                public Line[] Lines { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY18", source, attribute);
        extensions
            .GetMembers("AddLine")
            .ShouldBeEmpty();
        extensions
            .GetMembers("AddNamedLine")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("public Line Lines { get; set; }")]
    [Arguments("public Line[] Lines { get; }")]
    [Arguments("public PlainLine[] Lines { get; set; }")]
    [Arguments("public ManualLine[] Lines { get; set; }")]
    [Arguments("public FactoryLine[] Lines { get; set; }")]
    [Arguments("[SkipAutoInitialization] public Line[] Lines { get; set; }")]
    public async Task GivenAnUnsupportedCollectionTargetThenTheShortcutIsReportedAndOmitted(string property)
    {
        // Arrange
        const string Attribute = "Shortcut(\"AddLine\", Parameters = new[] { \"Name\" })";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public string Name { get; set; }
            }

            public sealed class PlainLine
            {
                public string Name { get; set; }
            }

            [Fluentify, AutoInitializeWith(nameof(Create))]
            public sealed class FactoryLine
            {
                private FactoryLine(string name) { Name = name; }
                public string Name { get; set; }
                public static FactoryLine Create() => new FactoryLine("New");
            }

            [Fluentify, SkipAutoInitialization]
            public sealed class ManualLine
            {
                public string Name { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                public bool IsEnabled { get; set; }

                [{{Attribute}}]
                {{property}}
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY18", source, Attribute);
        extensions
            .GetMembers("AddLine")
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("Shortcut(\"AddLine\")")]
    [Arguments("Shortcut(\"AddLine\", true, Parameters = new[] { nameof(Line.Name) })")]
    [Arguments("Shortcut(\"AddLine\", typeof(string), nameof(string.Empty), Parameters = new[] { nameof(Line.Name) })")]
    [Arguments("Shortcut(\"AddLine\", Configure = null, Parameters = new[] { nameof(Line.Name) })")]
    [Arguments("Shortcut(\"AddLine\", Configure = nameof(Details), Parameters = new[] { nameof(Line.Name) })")]
    public async Task GivenInvalidCollectionShortcutArgumentsThenALaterValidDeclarationCanUseTheSameName(string attribute)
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
                public Line Details { get; set; }

                [{{attribute}}]
                [Shortcut("AddLine", Parameters = new[] { nameof(Line.Name) })]
                public Line[] Lines { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY18", source, attribute);
        IMethodSymbol method = extensions
            .GetMembers("AddLine")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        method.Parameters[1].Name.ShouldBe("name");
    }

    [Test]
    public async Task GivenACollectionShortcutThatWouldReplaceAParamsCallThenTheUsualUpdateIsPreserved()
    {
        // Arrange
        const string Attribute = "Shortcut(\"WithNodes\", Parameters = new[] { nameof(Node.Left), nameof(Node.Right) })";
        const string Source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Node
            {
                public Node Left { get; set; }
                public Node Right { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                [{{Attribute}}]
                public Node[] Nodes { get; set; }

                public Settings Append(Node a, Node b) => this.WithNodes(a, b);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        AssertError(diagnostics, "FLTFY19", Source, Attribute);
        extensions
            .GetMembers("WithNodes")
            .OfType<IMethodSymbol>()
            .Count(method => method.Parameters[1].IsParams)
            .ShouldBe(1);
    }

    [Test]
    [Arguments("With")]
    [Arguments("SettingsExtensions")]
    public async Task GivenAReservedNameThenTheCollectionShortcutIsReportedAndOmitted(string name)
    {
        // Arrange
        string attribute = $$"""Shortcut("{{name}}", Parameters = new[] { nameof(Line.Name) })""";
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
                [{{attribute}}]
                public Line[] Lines { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, attribute);
        extensions
            .GetMembers(name)
            .OfType<IMethodSymbol>()
            .Where(method => method.Parameters[1].Type.SpecialType == SpecialType.System_String)
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("public void AddLine(string name) { }", 0)]
    [Arguments("public void AddLine<T>(T name) { }", 0)]
    [Arguments("public System.Action<string> AddLine { get; }", 0)]
    [Arguments("[Descriptor(\"AddLine\")] public string Label { get; set; }", 1)]
    [Arguments("[Shortcut(\"AddLine\", Parameters = new[] { nameof(Line.Label) })]", 1)]
    public async Task GivenAConflictingCollectionSignatureThenTheShortcutIsReportedAndOmitted(string conflict, int expectedMethods)
    {
        // Arrange
        const string Attribute = "Shortcut(\"AddLine\", Parameters = new[] { nameof(Line.Name) })";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public string Name { get; set; }
                public string Label { get; set; }
            }

            [Fluentify]
            public sealed class Settings
            {
                {{conflict}}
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
            .Length.ShouldBe(expectedMethods);
    }
}