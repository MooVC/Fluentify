namespace Fluentify.Syntax.PropertyExtensionsTests.InitializationTests;

public sealed class WhenGetInitializationIsCalled
{
    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => PropertyExtensions.Initialization.GetInitialization(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(PropertyExtensions_GetEnumerableExtensionMethodBody_Resources.GetInitializationTypeRequired);
    }
}