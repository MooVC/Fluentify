namespace Fluentify.Console.Record.ScheduleTests;

public sealed class WhenCollectionsAreUpdated
{
    private const string Name = "Training";

    [Test]
    public void GivenADefaultImmutableArrayThenReplacementAndClearingInitializeTheCopies()
    {
        // Arrange
        var original = new Schedule(Name, default, []);

        // Act
        Schedule replaced = original.ReplaceHours(9, 12);
        Schedule cleared = original.ClearHours();

        // Assert
        original.Hours.IsDefault.ShouldBeTrue();
        replaced.Hours
            .ToArray()
            .ShouldBe(new[] { 9, 12 });
        cleared.Hours.IsDefault.ShouldBeFalse();
        cleared.Hours.IsEmpty.ShouldBeTrue();
    }

    [Test]
    public void GivenOnlyAReplacementNameThenTheOriginalListIsUnchanged()
    {
        // Arrange
        const string First = "Alex";
        const string Second = "Sam";
        var original = new Schedule(Name, [9], [First]);

        // Act
        Schedule replaced = original.ReplaceAttendees(Second, Second);
        Schedule appended = replaced.WithAttendees(First);

        // Assert
        replaced.ShouldNotBeSameAs(original);
        replaced.Name.ShouldBe(original.Name);
        replaced.Hours.ShouldBe(original.Hours);
        replaced.Attendees.ShouldBe(new[] { Second, Second });
        original.Attendees.ShouldBe(new[] { First });
        appended.Attendees.ShouldBe(new[] { Second, Second, First });
    }

    [Test]
    public void GivenOnlyAClearNameThenMissingNotesBecomeAnEmptyCollection()
    {
        // Arrange
        const string Note = "Bring a notebook";
        var original = new Schedule(Name, [9], []);

        // Act
        Schedule cleared = original.ClearNotes();
        Schedule appended = cleared.WithNotes(Note);

        // Assert
        original.Notes.ShouldBeNull();
        cleared.Notes
            .ShouldNotBeNull()
            .ShouldBeEmpty();
        appended.Notes
            .ShouldNotBeNull()
            .ShouldBe(new[] { Note });
    }
}