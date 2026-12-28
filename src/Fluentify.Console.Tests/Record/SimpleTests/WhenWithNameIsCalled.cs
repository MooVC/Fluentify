namespace Fluentify.Console.Record.SimpleTests;

public sealed class WhenWithNameIsCalled
{
    [Test]
    public void GivenNullValueThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new Simple().WithName(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("value");
        exception.Message.ShouldStartWith("A non-null argument is required.");
    }

    [Test]
    [Arguments("Avery Brooks")]
    [Arguments("")]
    [Arguments(" ")]
    public void GivenANameThenTheValueIsApplied(string name)
    {
        // Arrange
        var original = new Simple
        {
            Age = Random.Shared.Next(),
            Attributes = [new(), new()],
            Name = "Patrick Stewart",
        };

        // Act
        Simple actual = original.WithName(name);

        // Assert
        actual.ShouldNotBeSameAs(original);
        actual.Age.ShouldBe(original.Age);
        actual.Attributes.ShouldBeEquivalentTo(original.Attributes);
        actual.Name.ShouldBeEquivalentTo(name);
    }

    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange
        Simple? subject = default;

        // Act
        Func<Simple> act = () => subject!.WithName("Avery Brooks");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe(nameof(subject));
        exception.Message.ShouldStartWith("A non-null argument is required.");
    }
}