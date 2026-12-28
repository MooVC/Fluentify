namespace Fluentify.Console.Class.SimpleTests;

public sealed class WhenWithIsCalled
{
    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange
        Simple? subject = default;

        // Act
        Action act = () => subject!.With();

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe(nameof(subject));
        exception.Message.ShouldStartWith("A non-null argument is required.");
    }

    [Test]
    public void GivenNameFactoryReturningNullThenArgumentNullExceptionIsThrown()
    {
        // Arrange
        var subject = new Simple();

        // Act
        Action act = () => subject.With(name: () => default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith("A non-null argument is required.");
    }
}