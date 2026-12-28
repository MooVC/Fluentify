namespace Fluentify.Visitors.GenerateExtensionsWhenPropertyVisitedTests;

public sealed class WhenObserveIsCalled
{
    [Test]
    public void GivenNullInstanceThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new GenerateExtensionsWhenPropertyVisited().Observe(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("instance");
        exception.Message.ShouldStartWith(GenerateExtensionsWhenPropertyVisited_Resources.ObserveInstanceRequired);
    }
}