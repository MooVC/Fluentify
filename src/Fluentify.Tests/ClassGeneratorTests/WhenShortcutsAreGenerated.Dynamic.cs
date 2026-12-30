namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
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