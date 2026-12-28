namespace Fluentify.Semantics.ISymbolExtensionsTests;

using static Fluentify.Semantics.ISymbolExtensions_Resources;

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
        exception.Message.ShouldStartWith(HasIgnoreSymbolRequired);
    }
}