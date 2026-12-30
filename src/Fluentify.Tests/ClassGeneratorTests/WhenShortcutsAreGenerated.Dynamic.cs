namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("List<dynamic>", "List<object>", "new object()")]
    [Arguments("dynamic[]", "object[]", "new object()")]
    [Arguments("Dictionary<string, List<dynamic>>", "Dictionary<string, List<object>>", "new KeyValuePair<string, List<object>>(\"id\", new List<object>())")]
    [Arguments("(dynamic First, int Second)", "(object First, int Second)", "(new object(), 1)")]
    public async Task GivenAnInheritedNestedDynamicTypeThenOnlyActualDynamicArgumentsUseObject(
        string declaration,
        string expected,
        string argument)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            public class Base
            {
                public {{declaration}} Data { get; set; }
            }

            [Fluentify]
            public sealed class Settings<@dynamic> : Base
            {
                public @dynamic Value { get; set; }
            }

            public static class Consumer
            {
                public static {{expected}} Update(Settings<int> settings) => settings
                    .WithValue(42)
                    .WithData({{argument}})
                    .Data;
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithData")
            .OfType<IMethodSymbol>()
            .SelectMany(method => method.Parameters.Skip(1))
            .Select(parameter => parameter.Type.ToDisplayString())
            .ShouldAllBe(type => !type.Contains("dynamic", StringComparison.Ordinal));
    }

    [Test]
    [Arguments("int data")]
    [Arguments("params int[] data")]
    [Arguments("in int data")]
    [Arguments("int data, bool enabled = true")]
    public async Task GivenATypedInstanceSetterThenBothDynamicBuildersCompileInLegacyConsumers(string parameters)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings<T> where T : struct
            {
                public dynamic Data { get; set; } = 1;

                public Settings<T> WithData({{parameters}}) => this;

                public Settings<T> Update() => this
                    .WithData(value => "next")
                    .WithData(1, value => "last");
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithData")
            .OfType<IMethodSymbol>()
            .Count(method => method.Parameters[^1].Type.TypeKind == TypeKind.Delegate)
            .ShouldBe(2);
    }

    [Test]
    [Arguments("")]
    [Arguments("public Settings<@dynamic> WithData(object data) => this;")]
    public async Task GivenATypeParameterNamedDynamicThenOnlyTheInheritedDynamicValueUsesObject(string setter)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            public class Base
            {
                public dynamic Data { get; set; }
            }

            [Fluentify]
            public sealed class Settings<@dynamic> : Base
            {
                public @dynamic Value { get; set; }

                {{setter}}
            }

            public static class Consumer
            {
                public static Settings<int> Update(Settings<int> settings) => settings
                    .WithValue(1)
                    .WithData("item", value => value)
                    .WithData(value => value);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithData")
            .OfType<IMethodSymbol>()
            .Count(method => method.Parameters[1].Type.SpecialType == SpecialType.System_Object)
            .ShouldBe(2);
        extensions
            .GetMembers("WithValue")
            .OfType<IMethodSymbol>()
            .Any(method => method.Parameters[1].Type is ITypeParameterSymbol { Name: "dynamic" })
            .ShouldBeTrue();
    }
}