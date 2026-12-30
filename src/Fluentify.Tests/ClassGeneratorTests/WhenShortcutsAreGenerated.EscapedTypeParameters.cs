namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("null")]
    [Arguments("class")]
    [Arguments("string")]
    [Arguments("true")]
    [Arguments("where")]
    public async Task GivenAKeywordPropertyThenTheSetterAndCopyUseAnEscapedIdentifier(string keyword)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings<@int>
            {
                public string @{{keyword}} { get; set; }
                public @int Count { get; set; }
            }

            public static class Consumer
            {
                public static string Update() => new Settings<int>()
                    .With{{keyword}}("first")
                    .WithCount(1)
                    .With(@{{keyword}}: () => "second")
                    .@{{keyword}};
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers($"With{keyword}")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("dynamic, string", 1)]
    [Arguments("string, dynamic", 2)]
    public async Task GivenAnInheritedDictionaryThenTheActualDynamicArgumentIsDistinctFromTheTypeParameter(string arguments, int position)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            public class Parent
            {
                [Descriptor(Set = "SetData", Remove = "RemoveData")]
                public Dictionary<{{arguments}}> Data { get; set; }
            }

            [Fluentify]
            public sealed class Settings<@dynamic> : Parent
            {
                public @dynamic Tag { get; set; }

                public Settings<int> Update(Settings<int> settings) => settings
                    .SetData("code", "value")
                    .RemoveData("code")
                    .WithTag(42);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol setter = extensions
            .GetMembers("SetData")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        setter.Parameters[position].Type.SpecialType.ShouldBe(SpecialType.System_Object);
        setter.TypeParameters.ShouldHaveSingleItem().Name.ShouldBe("dynamic");
    }

    [Test]
    [Arguments("@class", "Class", "class1")]
    [Arguments("@int", "Int", "int1")]
    [Arguments("T", "Int", "int")]
    [Arguments("itemValue", "Item", "item1")]
    public async Task GivenAConflictingWithParameterThenTheUpdateUsesAnAvailableIdentifier(
        string parameter,
        string property,
        string expected)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings<{{parameter}}>
            {
                public {{parameter}} {{property}} { get; set; }
            }

            public static class Consumer
            {
                public static Settings<int> Update(Settings<int> settings) => settings.With(() => 42);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol with = extensions
            .GetMembers("With")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        with.Parameters[1].Name.ShouldBe(expected);
    }

    [Test]
    public async Task GivenATypeParameterNamedClassThenTheDeclarationAndConstraintCompile()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Settings<@class> where @class : struct
            {
                public @class Item { get; set; }
            }

            public static class Consumer
            {
                public static Settings<int> Update(Settings<int> settings) => settings.WithItem(1);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol setter = extensions
            .GetMembers("WithItem")
            .OfType<IMethodSymbol>()
            .Where(method => method.Parameters.Length == 2 && method.Parameters[1].Type is ITypeParameterSymbol)
            .ShouldHaveSingleItem();
        ITypeParameterSymbol parameter = setter.TypeParameters.ShouldHaveSingleItem();
        parameter.Name.ShouldBe("class");
        parameter.HasValueTypeConstraint.ShouldBeTrue();
    }

    [Test]
    [Arguments("@class", "V", 1)]
    [Arguments("K", "@class", 2)]
    public async Task GivenAnEscapedDictionaryTypeParameterThenTheUpdateUsesTheCorrectType(string key, string value, int position)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings<{{key}}, {{value}}>
                where {{key}} : struct
                where {{value}} : struct
            {
                [Descriptor("Append", Set = "Store", Remove = "Forget", Clear = "ClearItems")]
                public Dictionary<{{key}}, {{value}}> Items { get; set; }
            }

            public static class Consumer
            {
                public static Settings<int, decimal> Update(Settings<int, decimal> settings) => settings
                    .Store(1, 2m)
                    .Forget(1)
                    .ClearItems()
                    .Append(new KeyValuePair<int, decimal>(2, 3m));
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol store = extensions
            .GetMembers("Store")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        store.Parameters[position].Type.TypeKind.ShouldBe(TypeKind.TypeParameter);
        store.Parameters[position].Type.Name.ShouldBe("class");
    }
}