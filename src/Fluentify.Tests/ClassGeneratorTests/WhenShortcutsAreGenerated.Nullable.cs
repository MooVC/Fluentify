namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("class", "T")]
    [Arguments("struct", "T?")]
    public async Task GivenAConstrainedNullablePropertyThenTheShortcutClearsItsValue(string constraint, string type)
    {
        // Arrange
        string source = $$"""
            #nullable enable
            using Fluentify;

            [Fluentify]
            public sealed class Settings<T> where T : {{constraint}}
            {
                [Descriptor("ConfiguredAs")]
                [Shortcut("WithoutDetails")]
                public T? Details { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp9);

        // Assert
        diagnostics.ShouldBeEmpty();
        await AssertClearingShortcutAsync(extensions, "WithoutDetails", "ConfiguredAs", type);
    }

    [Test]
    public async Task GivenAHiddenCustomDescriptorThenTheShortcutIsPublicAndTheSetterRemainsInternal()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Hide, Descriptor("Scored"), Shortcut("WithoutScore")]
                public int? Score { get; set; }

                [Ignore, Shortcut("WithoutScore")]
                public int? PreviousScore { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        await AssertClearingShortcutAsync(extensions, "WithoutScore", "Scored", "int?");
        extensions
            .GetMembers("WithoutScore")
            .ShouldHaveSingleItem()
            .DeclaredAccessibility.ShouldBe(Accessibility.Public);
        extensions
            .GetMembers("Scored")
            .ShouldHaveSingleItem()
            .DeclaredAccessibility.ShouldBe(Accessibility.Internal);
    }

    [Test]
    public async Task GivenACollectionDescriptorAcceptingNoArgumentsThenTheConflictingShortcutIsOmitted()
    {
        // Arrange
        const string Attribute = "Shortcut(\"WithoutScore\")";
        const string Source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{Attribute}}]
                public int? Score { get; set; }

                [Descriptor("WithoutScore")]
                public int[] Scores { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        AssertError(diagnostics, "FLTFY19", Source, Attribute);
        IMethodSymbol append = extensions
            .GetMembers("WithoutScore")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        append.Parameters[1].IsParams.ShouldBeTrue();
    }

    [Test]
    public async Task GivenANullableValueTypeThenTheShortcutUsesATypedDefaultInCSharp73()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("WithoutCount")]
                public System.Nullable<int> Count { get; set; }

                public Settings Reset() => this.WithoutCount();
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        await AssertClearingShortcutAsync(extensions, "WithoutCount", "WithCount", "int?");
    }

    [Test]
    [Arguments("string?", "string")]
    [Arguments("Details?", "global::Details")]
    public async Task GivenANullableReferenceThenTheShortcutUsesTheCustomValueOverload(string type, string expected)
    {
        // Arrange
        string source = $$"""
            #nullable enable
            using Fluentify;

            public sealed class Details { }

            public static partial class SettingsExtensions
            {
                public static Settings DescribedAs(this Settings subject, int value) => subject;
            }

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor("DescribedAs")]
                [Shortcut("WithoutDescription")]
                public {{type}} Description { get; set; }

                public Settings Reset() => this.WithoutDescription();
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp9);

        // Assert
        diagnostics.ShouldBeEmpty();
        await AssertClearingShortcutAsync(extensions, "WithoutDescription", "DescribedAs", expected);
    }

    [Test]
    [Arguments("AllowNull")]
    [Arguments("MaybeNull")]
    public async Task GivenAnAttributeAcceptingNullThenTheShortcutCanClearANonNullableReference(string attribute)
    {
        // Arrange
        string source = $$"""
            #nullable enable
            using Fluentify;
            using System.Diagnostics.CodeAnalysis;

            namespace System.Diagnostics.CodeAnalysis
            {
                internal sealed class {{attribute}}Attribute : System.Attribute { }
            }

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                [Shortcut("WithoutDescription")]
                public string Description { get; set; } = string.Empty;
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp9);

        // Assert
        diagnostics.ShouldBeEmpty();
        await AssertClearingShortcutAsync(extensions, "WithoutDescription", "WithDescription", "string");
    }

    [Test]
    [Arguments("public string Description { get; set; } = string.Empty;")]
    [Arguments("public int Description { get; set; }")]
    [Arguments("[DisallowNull] public bool? Description { get; set; }")]
    [Arguments("[DisallowNull] public string? Description { get; set; }")]
    [Arguments("public T? Description { get; set; }")]
    [Arguments("public string? Description { get; }")]
    public async Task GivenAPropertyThatCannotBeClearedThenTheShortcutIsReportedAndOmitted(string property)
    {
        // Arrange
        const string Attribute = "Shortcut(\"WithoutDescription\")";
        string source = $$"""
            #nullable enable
            using Fluentify;
            using System.Diagnostics.CodeAnalysis;

            namespace System.Diagnostics.CodeAnalysis
            {
                internal sealed class DisallowNullAttribute : System.Attribute { }
            }

            [Fluentify]
            public sealed class Settings<T>
            {
                [{{Attribute}}]
                {{property}}

                public int Count { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp9);

        // Assert
        AssertError(diagnostics, "FLTFY18", source, Attribute);
        extensions
            .GetMembers("WithoutDescription")
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("null")]
    [Arguments("Parameters = null")]
    [Arguments("Parameters = new string[] { }")]
    [Arguments("Configure = null")]
    [Arguments("Configure = nameof(Details)")]
    public async Task GivenExplicitArgumentsThenInvalidShortcutsAreNotTreatedAsClearingShortcuts(string arguments)
    {
        // Arrange
        string attribute = $"Shortcut(\"WithoutDescription\", {arguments})";
        string source = $$"""
            #nullable enable
            using Fluentify;

            public sealed class Options { }

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                public string? Description { get; set; }

                public Options Details { get; set; } = new Options();
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp9);

        // Assert
        AssertError(diagnostics, "FLTFY18", source, attribute);
        extensions
            .GetMembers("WithoutDescription")
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAnExistingValueShortcutThenAConflictingClearingShortcutIsReportedAndOmitted()
    {
        // Arrange
        const string Attribute = "Shortcut(\"Reset\")";
        const string Source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("Reset", 1)]
                [{{Attribute}}]
                public int? Count { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        AssertError(diagnostics, "FLTFY19", Source, Attribute);
        extensions
            .GetMembers("Reset")
            .ShouldHaveSingleItem();
    }

    private static async Task AssertClearingShortcutAsync(INamedTypeSymbol extensions, string name, string descriptor, string type)
    {
        IMethodSymbol method = extensions
            .GetMembers(name)
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        method.Parameters.ShouldHaveSingleItem();
        string declaration = (await method.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain($"return {descriptor}(subject, value: default({type}));");
    }
}