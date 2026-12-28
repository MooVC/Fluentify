namespace Fluentify.Syntax.PropertyExtensionsTests.InitializationTests;

using static Fluentify.Syntax.PropertyExtensions_Resources;

public sealed class WhenCreateIsCalled
{
    [Test]
    public void GivenNullKindThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => PropertyExtensions.Initialization
            .GetInitialization("string")
            .Create(default!, "Name");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("kind");
        exception.Message.ShouldStartWith(CreateKindRequired);
    }

    [Test]
    public void GivenNullPropertyNameThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => PropertyExtensions.Initialization
            .GetInitialization("string")
            .Create(new(), default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("propertyName");
        exception.Message.ShouldStartWith(CreatePropertyNameRequired);
    }
}