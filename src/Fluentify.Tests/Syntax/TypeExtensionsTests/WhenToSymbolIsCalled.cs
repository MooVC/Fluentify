namespace Fluentify.Syntax.TypeExtensionsTests;

public sealed class WhenToSymbolIsCalled
{
    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => TypeExtensions.ToSymbol(null!, false);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(TypeExtensions_ToSymbol_Resources.ToSymbolTypeRequired);
    }
}