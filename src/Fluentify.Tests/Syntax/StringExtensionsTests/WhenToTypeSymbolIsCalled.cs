namespace Fluentify.Syntax.StringExtensionsTests;

using static Fluentify.Syntax.StringExtensions_Resources;

public sealed class WhenToTypeSymbolIsCalled
{
    [Test]
    public void GivenNullSpellingThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => StringExtensions.ToTypeSymbol(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("spelling");
        exception.Message.ShouldStartWith(ToTypeSymbolSpellingRequired);
    }
}