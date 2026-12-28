namespace Fluentify.Console.AutoInitializeWithAttributeTests;

public sealed class WhenAutoInitializeWithAttributeIsConstructed
{
    [Test]
    public void GivenNullFactoryThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Func<AutoInitializeWithAttribute> act = () => new AutoInitializeWithAttribute(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("factory");
        exception.Message.ShouldStartWith("The attribute argument must not be null.");
    }
}