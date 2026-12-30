namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    private const string AppendLineValues = "Shortcut(\"Append\", Parameters = new[] { nameof(Line<U>.Quantity), nameof(Line<U>.Off) })";

    [Test]
    [Arguments("")]
    [Arguments("where U : struct")]
    [Arguments("where U : struct, System.IComparable<U>")]
    public async Task GivenATypeParameterThatCanBeUnmanagedThenTheShortcutCannotRedirectExistingAppends(string constraint)
    {
        // Arrange
        const string Consumer = """
            public static Settings<int, int> Update(Settings<int, int> settings) => settings.Append(1, 2);
            """;
        string source = CreateUnmanagedCollection(constraint, Consumer);
        string original = source.Replace($"[{AppendLineValues}]", string.Empty, StringComparison.Ordinal);

        // Act
        (ImmutableArray<Diagnostic> originalDiagnostics, INamedTypeSymbol originalExtensions) = await GenerateAsync(original, language: LanguageVersion.CSharp7_3);
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        originalDiagnostics.ShouldBeEmpty();
        AssertOnlyParamsAppend(originalExtensions);
        AssertError(diagnostics, "FLTFY19", source, AppendLineValues);
        AssertOnlyParamsAppend(extensions);
    }

    [Test]
    public async Task GivenAStructThatBecomesUnmanagedWhenClosedThenTheShortcutCannotRedirectExistingAppends()
    {
        // Arrange
        const string Value = """
            public struct Value<U>
            {
                public U Data;
            }
            """;
        const string Consumer = """
            public static Settings<Value<int>, int> Update(Settings<Value<int>, int> settings) => settings
                .Append(new Value<int>(), new Value<int>());
            """;
        string source = CreateUnmanagedCollection("where U : struct", Consumer, "Value<U>", Value);

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp8);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, AppendLineValues);
        AssertOnlyParamsAppend(extensions);
    }

    [Test]
    public async Task GivenAReferenceTypeConstraintThenTheShortcutAndUnmanagedAppendRemainCallable()
    {
        // Arrange
        const string Consumer = """
            public static Settings<int, string> Update(Settings<int, string> settings) => settings
                .Append(1, 2)
                .Append("one", "two");
            """;
        string source = CreateUnmanagedCollection("where U : class", Consumer);

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Append")
            .Length.ShouldBe(2);
    }

    [Test]
    [Arguments("unmanaged")]
    [Arguments("unmanaged, System.IComparable<T>")]
    public async Task GivenAnUnmanagedElementThenUpdatesAndShortcutsPreserveTheConstraintInCSharp73(string constraint)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public int Quantity { get; set; }
                public bool Active { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T> where T : {{constraint}}
            {
                [Descriptor("Append")]
                public T[] Items { get; set; }

                [Shortcut("AddLine", Parameters = new[] { nameof(Line.Quantity), nameof(Line.Active) })]
                public Line[] Lines { get; set; }
            }

            public static class Consumer
            {
                public static Settings<int> Update(Settings<int> settings) => settings
                    .Append(1, 2)
                    .AddLine(1, true);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        diagnostics.ShouldBeEmpty();
        foreach (string name in new[] { "Append", "AddLine", "With" })
        {
            IMethodSymbol method = extensions
                .GetMembers(name)
                .OfType<IMethodSymbol>()
                .ShouldHaveSingleItem();
            method.TypeParameters
                .ShouldHaveSingleItem()
                .HasUnmanagedTypeConstraint
                .ShouldBeTrue();
        }
    }

    private static string CreateUnmanagedCollection(string constraint, string consumer, string valueType = "U", string declaration = "")
    {
        return $$"""
            using Fluentify;

            {{declaration}}

            [Fluentify]
            public sealed class Line<U>
            {
                public {{valueType}} Quantity { get; set; }
                public {{valueType}} Off { get; set; }
            }

            [Fluentify]
            public sealed class Settings<T, U> where T : unmanaged {{constraint}}
            {
                [Descriptor("Append")]
                public T[] Items { get; set; }

                [{{AppendLineValues}}]
                public Line<U>[] Lines { get; set; }
            }

            public static class Consumer
            {
                {{consumer}}
            }
            """;
    }
}