namespace Fluentify.Visitors.GenerateExtensionsWhenPropertyVisitedTests;

using static Fluentify.Visitors.GenerateExtensionsWhenPropertyVisited_Resources;

public sealed class WhenObserveIsCalled
{
    [Test]
    public void GivenNullInstanceThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new GenerateExtensionsWhenPropertyVisited().Observe(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("instance");
        exception.Message.ShouldStartWith(ObserveInstanceRequired);
    }
}