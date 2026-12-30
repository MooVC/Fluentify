namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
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
}