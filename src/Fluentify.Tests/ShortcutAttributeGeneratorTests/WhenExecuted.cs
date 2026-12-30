namespace Fluentify.ShortcutAttributeGeneratorTests;

using Fluentify.Snippets;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;

[MethodDataSource(typeof(Frameworks), nameof(Frameworks.DefaultCases))]
public sealed class WhenExecuted
    : GeneratorTests<ShortcutAttributeGenerator>
{
    public WhenExecuted(ReferenceAssemblies assembly, LanguageVersion language)
        : base(assembly, language)
    {
    }

    [Test]
    public async Task GivenMultipleShortcutsThenPropertiesAndParametersAcceptConstantsAndStaticMembers()
    {
        // Arrange
        TestCode = """
            namespace Demo
            {
                using System;
                using Fluentify;

                public sealed class Schedule
                {
                    public Schedule(
                        [Shortcut("Monday", DayOfWeek.Monday)]
                        [Shortcut("Friday", DayOfWeek.Friday)]
                        DayOfWeek day)
                    {
                        Day = day;
                    }

                    public DayOfWeek Day { get; }

                    [Shortcut("Earliest", typeof(DateTime), nameof(DateTime.MinValue))]
                    [Shortcut("Today", typeof(DateTime), nameof(DateTime.Today))]
                    public DateTime Start { get; set; }

                    [Shortcut("AddSchedule", Parameters = new[] { nameof(Schedule.Start), nameof(Schedule.Day) })]
                    public Schedule[] Children { get; set; }
                }
            }
            """;

        var expected = new Generated(ShortcutAttributeGenerator.Source, typeof(ShortcutAttributeGenerator), "ShortcutAttribute");
        expected.IsExpectedIn(TestState);

        // Act & Assert
        await ActAndAssertAsync();
    }
}