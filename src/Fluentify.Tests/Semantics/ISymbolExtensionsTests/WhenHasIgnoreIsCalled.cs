namespace Fluentify.Semantics.ISymbolExtensionsTests;

public sealed class WhenHasIgnoreIsCalled
{
    [Test]
    public void GivenNullSymbolThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ISymbolExtensions.HasIgnore(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("symbol");
        exception.Message.ShouldStartWith(ISymbolExtensions_HasIgnore_Resources.HasIgnoreSymbolRequired);
    }
}