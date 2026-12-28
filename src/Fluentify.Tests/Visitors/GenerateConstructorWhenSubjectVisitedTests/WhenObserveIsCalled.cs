namespace Fluentify.Visitors.GenerateConstructorWhenSubjectVisitedTests;

public sealed class WhenObserveIsCalled
{
    [Test]
    public void GivenNullInstanceThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new GenerateConstructorWhenSubjectVisited().Observe(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("instance");
        exception.Message.ShouldStartWith(GenerateConstructorWhenSubjectVisited_Resources.ObserveInstanceRequired);
    }
}