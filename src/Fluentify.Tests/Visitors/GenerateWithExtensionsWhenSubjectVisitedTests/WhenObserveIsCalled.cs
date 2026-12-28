namespace Fluentify.Visitors.GenerateWithExtensionsWhenSubjectVisitedTests;

using static Fluentify.Visitors.GenerateWithExtensionsWhenSubjectVisited_Resources;

public sealed class WhenObserveIsCalled
{
    [Test]
    public void GivenNullInstanceThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new GenerateWithExtensionsWhenSubjectVisited().Observe(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("instance");
        exception.Message.ShouldStartWith(ObserveInstanceRequired);
    }
}