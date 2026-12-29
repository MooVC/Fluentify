namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("public Settings Customize() => this.WithKind(Kinds.Custom);")]
    [Arguments("public void Customize<T>(Func<Options, Options> builder) { }")]
    [Arguments("public void Customize<T>(Func<Options, T> builder) where T : struct { }")]
    [Arguments("public delegate Options Change(Options current, Options other); public void Customize(Change builder) { }")]
    [Arguments("public delegate int Change(Options current); public void Customize(Change builder) { }")]
    public async Task GivenAnInapplicableInstanceMethodThenTheBuilderOverloadCanUseTheSameName(string member)
    {
        // Arrange
        string source = $$"""
            using System;
            using Fluentify;

            public sealed class Options { }

            [Fluentify]
            public sealed class Settings
            {
                public sealed class Kinds
                {
                    public static readonly Kinds Custom = new Kinds();
                }

                [Shortcut("Customize", nameof(Kinds.Custom), Configure = nameof(Details))]
                public Kinds Kind { get; set; }

                public Options Details { get; set; }

                {{member}}

                public Settings Configure() => this.Customize(options => options);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol method = extensions
            .GetMembers("Customize")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        method.Parameters[1].Type
            .ToDisplayString()
            .ShouldBe("System.Func<Options, Options>");
    }

    [Test]
    public async Task GivenAnInternalNestedPropertyThenTheConfiguredShortcutRemainsInternal()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            internal sealed class Options { }

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut(value: nameof(string.Empty), name: "Clear", Configure = nameof(Details))]
                public string Message { get; set; }

                internal Options Details { get; set; }

                public Settings Configure() => this.Clear(details => details);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Clear")
            .ShouldHaveSingleItem()
            .DeclaredAccessibility
            .ShouldBe(Accessibility.Internal);
    }

    [Test]
    [Arguments("null")]
    [Arguments("\"\"")]
    [Arguments("\"  \"")]
    [Arguments("\"Missing\"")]
    [Arguments("nameof(Kind)")]
    [Arguments("nameof(Ignored)")]
    [Arguments("nameof(ReadOnly)")]
    [Arguments("nameof(Restricted)")]
    [Arguments("nameof(Skipped)")]
    [Arguments("nameof(Items)")]
    [Arguments("nameof(Label)")]
    [Arguments("nameof(Count)")]
    public async Task GivenAnInvalidConfigurationTargetThenOnlyTheConfiguredShortcutIsReportedAndOmitted(string target)
    {
        // Arrange
        string attribute = $"Shortcut(\"Apply\", nameof(Choice.Default), Configure = {target})";
        string source = $$"""
            using Fluentify;

            public sealed class Choice
            {
                public static Choice Default => new Choice();
            }

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                [Shortcut("Reset", nameof(Choice.Default))]
                public Choice Kind { get; set; }

                [Ignore]
                public Choice Ignored { get; set; }

                public Choice ReadOnly => Choice.Default;
                public Choice Restricted { get; private set; }

                [SkipAutoInitialization]
                public Choice Skipped { get; set; }

                public Choice[] Items { get; set; }
                public string Label { get; set; }
                public int Count { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY18", source, attribute);
        extensions
            .GetMembers("Apply")
            .ShouldBeEmpty();
        extensions
            .GetMembers("Reset")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("true", "\"Missing\"")]
    [Arguments("42", "nameof(Details)")]
    public async Task GivenAnInvalidShortcutThenALaterValidDeclarationCanUseTheSameName(string value, string target)
    {
        // Arrange
        string invalid = $"Shortcut(\"Enable\", {value}, Configure = {target})";
        string source = $$"""
            using Fluentify;

            public sealed class Options { }

            [Fluentify]
            public sealed class Settings
            {
                [{{invalid}}]
                [Shortcut("Enable", true, Configure = nameof(Details))]
                public bool IsEnabled { get; set; }

                public Options Details { get; set; }

                public Settings Configure() => this.Enable(options => options);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY18", source, invalid);
        extensions
            .GetMembers("Enable")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("public void Apply<TResult>(Func<Options<T>, TResult> builder) { }")]
    [Arguments("public delegate Options<T> Change(Options<T> options); public void Apply(Change builder) { }")]
    public async Task GivenAConflictingBuilderOnAGenericClassThenTheShortcutIsReportedAndOmitted(string member)
    {
        // Arrange
        const string Attribute = "Shortcut(\"Apply\", true, Configure = nameof(Details))";
        string source = $$"""
            using System;
            using Fluentify;

            public sealed class Options<T> { }

            [Fluentify]
            public sealed class Settings<T>
            {
                public Options<T> Details { get; set; }

                {{member}}

                [{{Attribute}}]
                public bool IsEnabled { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        extensions
            .GetMembers("Apply")
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("[Shortcut(\"Apply\", false, Configure = nameof(Details))]", 1)]
    [Arguments("[Descriptor(\"Apply\")] public Options Other { get; set; }", 1)]
    [Arguments("public void Apply(Func<Options, Options> builder) { }", 0)]
    [Arguments("public void Apply<T>(Func<Options, T> builder) { }", 0)]
    [Arguments("public void Apply<T>(T builder) where T : Delegate { }", 0)]
    [Arguments("public delegate Options Change(Options options); public void Apply(Change builder) { }", 0)]
    [Arguments("public void Apply(Func<Options, Options> builder, int a = 0) { } public void Apply(Func<Options, Options> builder, bool b = true) { }", 0)]
    [Arguments("public void Apply(params Func<Options, Options>[] builders) { }", 0)]
    [Arguments("public Action<Func<Options, Options>> Apply { get; set; }", 0)]
    public async Task GivenAConflictingBuilderThenTheConfiguredShortcutIsReportedAndOmitted(string conflict, int expectedBuilders)
    {
        // Arrange
        const string Attribute = "Shortcut(\"Apply\", true, Configure = nameof(Details))";
        string source = $$"""
            using System;
            using Fluentify;

            public sealed class Options { }

            [Fluentify]
            public sealed class Settings
            {
                public Options Details { get; set; }

                {{conflict}}
                [{{Attribute}}]
                public bool IsEnabled { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Attribute);
        extensions
            .GetMembers("Apply")
            .OfType<IMethodSymbol>()
            .Count(method => method.Parameters.Length == 2 && method.Parameters[1].Name == "builder")
            .ShouldBe(expectedBuilders);
    }
}