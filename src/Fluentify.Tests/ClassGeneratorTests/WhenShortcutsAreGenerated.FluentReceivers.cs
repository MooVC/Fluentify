namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed partial class WhenShortcutsAreGenerated
{
    private static readonly string[] _appendCalls =
    [
        "var updated = settings.Append(1, true);",
        "var updated = settings.WithCount(3).Append(1, true);",
        "var next = settings.WithCount(3); var updated = next.Append(1, true);",
        "var updated = SettingsExtensions.Append(settings, 1, true);",
        "var updated = settings?.WithCount(3)?.Append(1, true);",
        "var updated = (settings.WithCount(3)).Append(1, true);",
        "var updated = (settings.WithCount(3) ?? settings).Append(1, true);",
        "var updated = SettingsExtensions.WithCount(settings, 3).Append(1, true);",
    ];

    public static IEnumerable<TestDataRow<(string Element, string Call, bool Inferred, bool OtherOverload)>> AppendCalls()
    {
        string[] elements = ["Cell<string>", "Cell<TTag>", "Cell<int>"];
        bool[] switches = [false, true];

        return from element in elements
               from call in _appendCalls
               from inferred in switches
               from otherOverload in switches
               select new TestDataRow<(string, string, bool, bool)>((element, call, inferred, otherOverload));
    }

    [Test]
    [MethodDataSource(nameof(AppendCalls))]
    public async Task GivenAFluentReceiverThenOnlyExistingTwoItemAppendsPreventTheShortcut(
        string element,
        string call,
        bool inferred,
        bool otherOverload)
    {
        // Arrange
        const string SingleConversion = """
            public struct Cell<T>
            {
                public static implicit operator Cell<T>(T value) => default;
            }
            """;
        bool canAppendBoth = element != "Cell<int>";
        string create = inferred ? $"Factory.Create(default({element}))" : $"new Settings<{element}>()";
        string before = otherOverload ? "settings.Append(1);" : string.Empty;
        string consumer = $$"""
            public static class Factory
            {
                public static Settings<T> Create<T>(T value) where T : struct => new Settings<T>();
            }

            public static class Consumer
            {
                public static int Count<TTag>()
                {
                    var settings = {{create}};
                    {{before}}
                    {{call}}
                    return updated.Items.Length;
                }
            }
            """;
        const string Members = """
            public int Count { get; set; }

            public void Append(int value) { }
            """;
        string source = CreateCellSubject(canAppendBoth ? ConvertibleCell : SingleConversion, consumer, members: Members);

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, language: LanguageVersion.CSharp7_3);

        // Assert
        if (canAppendBoth)
        {
            AssertError(diagnostics, "FLTFY19", source, AppendCellValues);
            AssertOnlyParamsAppend(extensions);
        }
        else
        {
            diagnostics.ShouldBeEmpty();
            extensions
                .GetMembers("Append")
                .Length.ShouldBe(2);
        }
    }
}