namespace Fluentify.Console.Record.ReminderTests;

public sealed class WhenEnableIsCalled
{
    [Test]
    public void GivenADisabledReminderThenChainedShortcutsApplyTheirConstantsToACopy()
    {
        // Arrange
        const string Message = "Back up \"C:\\Data\"\nVerify the copy.";
        var original = new Reminder(DayOfWeek.Monday, false, string.Empty);

        // Act
        Reminder actual = original
            .Enable()
            .OnFriday()
            .ForBackup();

        // Assert
        actual.ShouldNotBeSameAs(original);
        actual.ShouldBe(new Reminder(DayOfWeek.Friday, true, Message));
        original.ShouldBe(new Reminder(DayOfWeek.Monday, false, string.Empty));
    }

    [Test]
    public void GivenLiteralAndMemberShortcutsThenEachSuppliesItsOwnMessage()
    {
        // Arrange
        var original = new Reminder();

        // Act
        Reminder labeled = original
            .Enable()
            .LabelEmpty();
        Reminder cleared = labeled.ClearMessage();
        Reminder line = cleared.UseNewLine();

        // Assert
        labeled.Message.ShouldBe("Empty");
        cleared.Message.ShouldBe(string.Empty);
        line.Message.ShouldBe(Environment.NewLine);
    }

    [Test]
    public void GivenMultipleShortcutsThenEachCanBeChainedWithTheOrdinaryMethod()
    {
        // Arrange
        var original = new Reminder(DayOfWeek.Monday, false, string.Empty);

        // Act
        Reminder enabled = original.Enable();
        Reminder disabled = enabled.Disable();
        Reminder restored = disabled.IsEnabled(true);

        // Assert
        enabled.IsEnabled.ShouldBeTrue();
        disabled.IsEnabled.ShouldBeFalse();
        restored.ShouldBe(enabled);
    }

    [Test]
    public void GivenTextResemblingAGeneratedTypeThenTheWholeValueIsPreserved()
    {
        // Arrange
        var reminder = new Reminder();

        // Act
        Reminder actual = reminder.ForDocumentation();

        // Assert
        actual.Message.ShouldBe("Attribute/**/");
    }

    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange
        Reminder? subject = default;

        // Act
        Func<Reminder> act = () => subject!.Enable();

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }
}