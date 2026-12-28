namespace Fluentify.Syntax.PropertyExtensionsTests.InitializationTests;

using static Fluentify.Syntax.PropertyExtensions_Resources;

public sealed class WhenGetInitializationIsCalled
{
    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => PropertyExtensions.Initialization.GetInitialization(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(GetInitializationTypeRequired);
    }
}