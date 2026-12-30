namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    private const string AppendCellValues = "Shortcut(\"Append\", Parameters = new[] { nameof(Line.Number), nameof(Line.Enabled) })";
    private const string ConvertibleCell = """
        public interface ICell<TKey> { }

        public struct Cell<TKey> : ICell<TKey>
        {
            public static implicit operator Cell<TKey>(int value) => default;
            public static implicit operator Cell<TKey>(bool value) => default;
        }
        """;

    [Test]
    [Arguments("new Derived<Cell<string>>()", false)]
    [Arguments("new Derived<Cell<string>>()", true)]
    [Arguments("Factory.Create(default(Cell<string>))", false)]
    [Arguments("Factory.Create(default(Cell<string>))", true)]
    [Arguments("Factory.Create(default(Cell<string>)).Append(1)", false)]
    [Arguments("new Wrapper<Cell<string>>().Settings", false)]
    [Arguments("new Wrapper<Cell<string>>().Settings", true)]
    public async Task GivenAnIndirectlyConstructedSubjectThenTheShortcutCannotRedirectExistingAppends(string receiver, bool external)
    {
        // Arrange
        MetadataReference? dependency = external ? await CreateCellLibraryAsync(ConvertibleCell) : default;
        string consumer = $$"""
            public sealed class Derived<T> : Settings<T> where T : struct { }

            public static class Factory
            {
                public static Settings<T> Create<T>(T value) where T : struct => new Settings<T>();
            }

            public sealed class Wrapper<T> where T : struct
            {
                public Settings<T> Settings { get; } = new Settings<T>();
            }

            public static class Consumer
            {
                public static int CountItems()
                {
                    var settings = {{receiver}};
                    var updated = settings.Append(1, true);
                    return updated.Items.Length;
                }
            }
            """;
        string source = CreateCellSubject(external ? string.Empty : ConvertibleCell, consumer);

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(
            source,
            language: LanguageVersion.CSharp7_3,
            dependency: dependency);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, AppendCellValues);
        AssertOnlyParamsAppend(extensions);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAConstraintOnAnotherTypeParameterThenTheConstructedSubjectDeterminesTheConversion(bool external)
    {
        // Arrange
        MetadataReference? dependency = external ? await CreateCellLibraryAsync(ConvertibleCell) : default;
        const string Consumer = """
            public static class Consumer
            {
                public static int CountItems()
                {
                    var settings = new Settings<string, Cell<string>>();
                    var updated = settings.Append(1, true);
                    return updated.Items.Length;
                }
            }
            """;
        string source = CreateCellSubject(
            external ? string.Empty : ConvertibleCell,
            Consumer,
            "Settings<TKey, T> where T : struct, ICell<TKey>");

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(
            source,
            language: LanguageVersion.CSharp7_3,
            dependency: dependency);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, AppendCellValues);
        AssertOnlyParamsAppend(extensions);
    }

    [Test]
    [Arguments("Settings<T> where T : struct", "Settings<Cell<T>>", false)]
    [Arguments("Settings<T> where T : struct", "Settings<Cell<T>>", true)]
    [Arguments("Settings<TTag, T> where T : struct", "Settings<T, Cell<string>>", false)]
    [Arguments("Settings<TTag, T> where T : struct", "Settings<T, Cell<string>>", true)]
    [Arguments("Settings<TKey, T> where T : struct, ICell<TKey>", "Settings<T, Cell<T>>", false)]
    [Arguments("Settings<TKey, T> where T : struct, ICell<TKey>", "Settings<T, Cell<T>>", true)]
    public async Task GivenAGenericCallerThenKnownConversionsStillProtectTheAppend(string subject, string receiver, bool external)
    {
        // Arrange
        MetadataReference? dependency = external ? await CreateCellLibraryAsync(ConvertibleCell) : default;
        string consumer = $$"""
            public static class Consumer
            {
                public static {{receiver}} Update<T>({{receiver}} settings) => settings.Append(1, true);
            }
            """;
        string source = CreateCellSubject(external ? string.Empty : ConvertibleCell, consumer, subject);

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(
            source,
            language: LanguageVersion.CSharp7_3,
            dependency: dependency);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, AppendCellValues);
        AssertOnlyParamsAppend(extensions);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAConversionFromOneOpenTypeThenDifferentArgumentsCannotEachChooseTheirOwnType(bool external)
    {
        // Arrange
        const string Cell = """
            public struct Cell<U> where U : struct
            {
                public static implicit operator Cell<U>(U value) => default;
            }
            """;
        MetadataReference? dependency = external ? await CreateCellLibraryAsync(Cell) : default;
        const string Consumer = """
            public static class Consumer
            {
                public static Settings<Cell<U>> Update<U>(Settings<Cell<U>> settings, U first, U second)
                    where U : struct => settings
                        .Append(first, second)
                        .Append(1, true);
            }
            """;
        string source = CreateCellSubject(external ? string.Empty : Cell, Consumer);

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(
            source,
            language: LanguageVersion.CSharp7_3,
            dependency: dependency);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Append")
            .Length.ShouldBe(2);
    }

    [Test]
    [Arguments("int", false)]
    [Arguments("int", true)]
    [Arguments("T", false)]
    [Arguments("T", true)]
    public async Task GivenAnOpenFactoryThenBothArgumentsMustConvertToTheSameClosedCell(string input, bool external)
    {
        // Arrange
        string cell = $$"""
            public struct Cell<T> where T : struct
            {
                public static implicit operator Cell<T>({{input}} value) => default;
            }
            """;
        MetadataReference? dependency = external ? await CreateCellLibraryAsync(cell) : default;
        const string Consumer = """
            public static class Consumer
            {
                public static Settings<Cell<T>> Create<T>() where T : struct => new Settings<Cell<T>>();

                public static int CountItems()
                {
                    var settings = Create<int>();
                    var updated = settings
                        .Append(1, 2)
                        .Append(1, true);
                    return updated.Items.Length;
                }
            }
            """;
        string source = CreateCellSubject(external ? string.Empty : cell, Consumer);

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(
            source,
            language: LanguageVersion.CSharp7_3,
            dependency: dependency);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Append")
            .Length.ShouldBe(2);
    }

    private static string CreateCellSubject(string cell, string consumer, string subject = "Settings<T> where T : struct", string members = "")
    {
        return $$"""
            using Fluentify;

            {{cell}}

            [Fluentify]
            public sealed class Line
            {
                public int Number { get; set; }
                public bool Enabled { get; set; }
            }

            [Fluentify]
            public class {{subject}}
            {
                {{members}}

                [Descriptor("Append")]
                public T[] Items { get; set; }

                [{{AppendCellValues}}]
                public Line[] Lines { get; set; }
            }

            {{consumer}}
            """;
    }
}