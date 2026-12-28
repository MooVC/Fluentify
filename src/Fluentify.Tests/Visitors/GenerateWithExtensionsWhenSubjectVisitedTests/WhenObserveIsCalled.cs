namespace Fluentify.Visitors.GenerateWithExtensionsWhenSubjectVisitedTests;

public sealed class WhenObserveIsCalled
{
    [Test]
    public void GivenNullInstanceThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new GenerateWithExtensionsWhenSubjectVisited().Observe(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("instance");
        exception.Message.ShouldStartWith(GenerateWithExtensionsWhenSubjectVisited_Resources.ObserveInstanceRequired);
    }
}