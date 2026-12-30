namespace Fluentify.DescriptorAttributeAnalyzerTests;

using Fluentify.Snippets;
using Microsoft.CodeAnalysis.Testing;

public partial class WhenExecuted
{
    public sealed class InheritedDescriptors
        : WhenExecuted
    {
        public InheritedDescriptors()
            : base(Records.ReferenceAssemblies, Records.LanguageVersion)
        {
        }

        [Test]
        public async Task GivenAConflictWithAnInheritedSetterThenTheDerivedPropertyIsReported()
        {
            // Arrange
            ExpectedDiagnostics.Add(Duplicate("WithTitle", "Title", "Name", "Child"));
            TestCode = """
                using Fluentify;

                [Fluentify]
                public record Parent([Descriptor("WithTitle")] string Name);

                [Fluentify]
                public sealed record Child(string Name, string {|#0:Title|}) : Parent(Name);
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("Name", "public class Name<T> { }")]
        [Arguments("get_Value", "public int Value { get; set; }")]
        public async Task GivenAnAccessibleBasePropertyThenItsDescriptorRemainsReserved(string inherited, string member)
        {
            // Arrange
            ExpectedDiagnostics.Add(Duplicate("WithAge", "Age", inherited, "User"));
            TestCode = $$"""
                using Fluentify;

                public class Person
                {
                    [Descriptor("WithAge")]
                    public string {{inherited}} { get; set; }
                }

                [Fluentify]
                public sealed class User : Person
                {
                    {{member}}
                    public int {|#0:Age|} { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenTwoDefaultNamesThatCollideThenTheSecondPropertyIsReported()
        {
            // Arrange
            ExpectedDiagnostics.Add(Duplicate("WithTitle", "WithTitle", "Title", "Book"));
            TestCode = """
                using Fluentify;

                [Fluentify]
                public sealed record Book(string Title, bool {|#0:WithTitle|});
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenIdenticalAttributePositionsInPartialClassesThenTheSecondDescriptorIsReported()
        {
            // Arrange
            ExpectedDiagnostics.Add(Duplicate("Change", "City", "Name", "Person"));
            TestState.Sources.Add("[Fluentify.Fluentify] public partial class Person { }");
            TestState.Sources.Add("""
                using Fluentify;

                public partial class Person
                {
                    [Descriptor("Change")]
                    public string Name { get; set; }
                }
                """);
            TestState.Sources.Add("""
                using Fluentify;

                public partial class Person
                {
                    [{|#0:Descriptor("Change")|}]
                    public string City { get; set; }
                }
                """);

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenAnIgnoredBasePropertyThenItsDescriptorIsExcludedFromConflicts()
        {
            // Arrange
            TestCode = """
                using Fluentify;

                [Fluentify]
                public record Parent([Ignore] string Name);

                [Fluentify]
                public sealed record Child([Descriptor("WithTitle")] string Name, string Title) : Parent(Name);
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenAReadOnlyPropertyThenItsDescriptorIsExcludedFromConflicts()
        {
            // Arrange
            TestCode = """
                using Fluentify;

                [Fluentify]
                public sealed class Person
                {
                    public string Name { get; set; }

                    [Descriptor("WithName")]
                    public string Text => Name;
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("string", "\"Renamed\"")]
        [Arguments("int[]", "Clear = \"ClearItems\"")]
        public async Task GivenADescriptorThatResetsAnInheritedSettingThenRemovalIsNotSuggested(string type, string arguments)
        {
            // Arrange
            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public record Parent([Descriptor({{arguments}})] {{type}} Items);

                [Fluentify]
                public sealed record Child([Descriptor("WithItems")] {{type}} Items) : Parent(Items);
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        private static DiagnosticResult Duplicate(string descriptor, string member, string other, string subject)
        {
            return new DiagnosticResult(DescriptorAttributeAnalyzer.DuplicateDescriptorRule)
                .WithArguments(descriptor, member, other, subject)
                .WithLocation(0);
        }
    }
}