namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using static Fluentify.ClassGeneratorTests.CollectionUpdateTests;

public sealed class WhenDictionaryDescriptorsAreInvalid
{
    [Test]
    [Arguments("Set = null, Remove = \"WithoutHeader\"")]
    [Arguments("Set = \"\", Remove = \"WithoutHeader\"")]
    [Arguments("Set = \"withHeader\", Remove = \"WithoutHeader\"")]
    [Arguments("Set = \"WithHeader\", Remove = null")]
    [Arguments("Set = \"WithHeader\", Remove = \"\"")]
    [Arguments("Set = \"WithHeader\", Remove = \"Without_Header\"")]
    [Arguments("Set = \"With\", Remove = \"WithoutHeader\"")]
    [Arguments("Set = \"WithHeader\", Remove = \"SettingsExtensions\"")]
    [Arguments("Set = \"HeadersFrom\", Remove = \"WithoutHeader\"")]
    [Arguments("Set = \"WithHeader\", Remove = \"HeadersFrom\"")]
    [Arguments("Set = \"ChangeHeader\", Remove = \"ChangeHeader\"")]
    public async Task GivenInvalidNamesThenTheOriginalDescriptorSurvivesWithoutEitherKeyOperation(string options)
    {
        // Arrange
        string attribute = $"Descriptor(\"HeadersFrom\", {options})";
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                public Dictionary<string, string> Headers { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, attribute);
        extensions
            .GetMembers("HeadersFrom")
            .ShouldNotBeEmpty();
        extensions
            .GetMembers()
            .OfType<IMethodSymbol>()
            .Where(method => method.Parameters.Length > 1 && method.Parameters[1].Type.SpecialType == SpecialType.System_String)
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("public string Headers { get; set; }")]
    [Arguments("public string[] Headers { get; set; }")]
    [Arguments("public IDictionary<string, string> Headers { get; set; }")]
    [Arguments("public IReadOnlyDictionary<string, string> Headers { get; set; }")]
    [Arguments("public Dictionary<string, string> Headers { get; }")]
    public async Task GivenAnUnsupportedPropertyThenNeitherKeyOperationIsGenerated(string property)
    {
        // Arrange
        const string Attribute = "Descriptor(Set = \"WithHeader\", Remove = \"WithoutHeader\")";
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{Attribute}}]
                {{property}}

                public int Value { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, Attribute);
        extensions
            .GetMembers("WithHeader")
            .ShouldBeEmpty();
        extensions
            .GetMembers("WithoutHeader")
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("Set", "public void Reset(string key, string value) { }", 0)]
    [Arguments("Remove", "public void Reset(string key) { }", 0)]
    [Arguments("Set", "[Descriptor(\"Reset\")] public int Count { get; set; }", 1)]
    [Arguments("Remove", "[Shortcut(\"Reset\", 0)] public int Count { get; set; }", 1)]
    [Arguments("Set", "[Descriptor(Clear = \"Reset\")] public int[] Lines { get; set; }", 1)]
    [Arguments("Remove", "[Descriptor(Replace = \"Reset\")] public int[] Lines { get; set; }", 1)]
    [Arguments("Set", "[Descriptor(Remove = \"Reset\")] public Dictionary<string, int> Counts { get; set; }", 1)]
    [Arguments("Remove", "[Descriptor(Set = \"Reset\")] public Dictionary<string, int> Counts { get; set; }", 1)]
    public async Task GivenAConflictingMemberThenTheOriginalMemberIsPreserved(string operation, string member, int expected)
    {
        // Arrange
        string other = operation == "Set" ? "Remove" : "Set";
        string attribute = $"Descriptor({operation} = \"Reset\", {other} = \"ChangeHeader\")";
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                {{member}}

                [{{attribute}}]
                public Dictionary<string, string> Headers { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, attribute);
        extensions
            .GetMembers("Reset")
            .Length.ShouldBe(expected);
        extensions
            .GetMembers("ChangeHeader")
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("Set", "Clear", 3)]
    [Arguments("Remove", "Replace", 2)]
    public async Task GivenAKeyOperationThenALaterConflictingCollectionDescriptorIsRejected(
        string keyOperation,
        string collectionOperation,
        int expectedParameters)
    {
        // Arrange
        string attribute = $"Descriptor({collectionOperation} = \"Reset\")";
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor({{keyOperation}} = "Reset")]
                public Dictionary<string, string> Headers { get; set; }

                [{{attribute}}]
                public int[] Lines { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, attribute);
        IMethodSymbol method = extensions
            .GetMembers("Reset")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        method.Parameters.Length.ShouldBe(expectedParameters);
        method.Parameters[1].Type.SpecialType.ShouldBe(SpecialType.System_String);
    }

    [Test]
    public async Task GivenHiddenAndIgnoredDictionariesThenOnlyTheHiddenKeyOperationsAreGeneratedAndTheyAreInternal()
    {
        // Arrange
        const string Source = """
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Ignore]
                [Descriptor(Set = "WithHeader", Remove = "invalid")]
                public Dictionary<string, string> History { get; set; }

                [Hide]
                [Descriptor(Set = "WithHeader", Remove = "WithoutHeader")]
                public Dictionary<string, string> Headers { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics
            .ShouldHaveSingleItem()
            .Id.ShouldBe("FLTFY02");
        extensions
            .GetMembers("WithHistory")
            .ShouldBeEmpty();
        extensions
            .GetMembers("WithHeader")
            .ShouldHaveSingleItem()
            .DeclaredAccessibility.ShouldBe(Accessibility.Internal);
        extensions
            .GetMembers("WithoutHeader")
            .ShouldHaveSingleItem()
            .DeclaredAccessibility.ShouldBe(Accessibility.Internal);
    }
}