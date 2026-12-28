namespace Fluentify.Syntax.PropertyExtensionsTests.InitializationTests;

public sealed class WhenCreateIsCalled
{
    [Test]
    public void GivenNullKindThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => PropertyExtensions.Initialization.GetInitialization("string").Create(null!, "Name");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("kind");
        exception.Message.ShouldStartWith(PropertyExtensions_GetEnumerableExtensionMethodBody_Resources.CreateKindRequired);
    }

    [Test]
    public void GivenNullPropertyNameThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => PropertyExtensions.Initialization.GetInitialization("string").Create(new(), null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("propertyName");
        exception.Message.ShouldStartWith(PropertyExtensions_GetEnumerableExtensionMethodBody_Resources.CreatePropertyNameRequired);
    }
}