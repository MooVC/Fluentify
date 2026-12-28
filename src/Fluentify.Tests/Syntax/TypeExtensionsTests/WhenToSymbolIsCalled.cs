namespace Fluentify.Syntax.TypeExtensionsTests;

using static Fluentify.Syntax.TypeExtensions_Resources;

public sealed class WhenToSymbolIsCalled
{
    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => TypeExtensions.ToSymbol(default!, false);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(ToSymbolTypeRequired);
    }
}