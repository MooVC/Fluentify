namespace Fluentify.Console.Class.WorkItemTests;

public sealed class WhenWithoutDescriptionIsCalled
{
    [Test]
    public void GivenACustomDescriptorThenOnlyTheDescriptionIsClearedOnTheCopy()
    {
        // Arrange
        const string Description = "Check the release notes";
        var item = new WorkItem { Title = "Review" };
        WorkItem original = item.DescribedAs(Description);

        // Act
        WorkItem cleared = original.WithoutDescription();

        // Assert
        cleared.ShouldNotBeSameAs(original);
        cleared.Description.ShouldBeNull();
        cleared.Title.ShouldBe(original.Title);
        original.Description.ShouldBe(Description);
    }

    [Test]
    public void GivenANamedValueShortcutThenAnEmptyDescriptionIsDistinctFromAnAbsentDescription()
    {
        // Arrange
        var item = new WorkItem();

        // Act
        WorkItem empty = item
            .WithoutDescription()
            .WithEmptyDescription();
        WorkItem cleared = empty.WithoutDescription();

        // Assert
        empty.Description.ShouldBe(string.Empty);
        cleared.Description.ShouldBeNull();
    }

    [Test]
    public void GivenANullSubjectThenTheGuardIdentifiesTheSubject()
    {
        // Arrange
        WorkItem? subject = default;

        // Act
        Func<WorkItem> act = () => subject!.WithoutDescription();

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }
}