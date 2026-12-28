namespace Fluentify.Console.DescriptorAttributeTests;

public sealed class WhenDescriptorAttributeIsConstructed
{
    [Test]
    public void GivenNullValueThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Func<DescriptorAttribute> act = () => new DescriptorAttribute(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("value");
        exception.Message.ShouldStartWith("The attribute argument must not be null.");
    }
}