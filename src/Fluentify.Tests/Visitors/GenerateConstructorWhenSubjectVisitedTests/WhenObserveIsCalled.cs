namespace Fluentify.Visitors.GenerateConstructorWhenSubjectVisitedTests;

using static Fluentify.Visitors.GenerateConstructorWhenSubjectVisited_Resources;

public sealed class WhenObserveIsCalled
{
    [Test]
    public void GivenNullInstanceThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new GenerateConstructorWhenSubjectVisited().Observe(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("instance");
        exception.Message.ShouldStartWith(ObserveInstanceRequired);
    }
}