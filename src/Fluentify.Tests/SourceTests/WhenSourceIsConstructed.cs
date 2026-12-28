namespace Fluentify.SourceTests;

using MooVC.Syntax;

public sealed class WhenSourceIsConstructed
{
    [Test]
    public void GivenNullContentThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => _ = new Source(null!, "Example");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("content");
        exception.Message.ShouldStartWith(Source_Resources.SourceContentRequired);
    }

    [Test]
    public void GivenNullHintThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => _ = new Source(Snippet.Empty, null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("hint");
        exception.Message.ShouldStartWith(Source_Resources.SourceHintRequired);
    }

    [Test]
    [Arguments("")]
    [Arguments("  ")]
    public void GivenBlankHintThenArgumentExceptionIsThrown(string hint)
    {
        // Arrange & Act
        Action act = () => _ = new Source(Snippet.Empty, hint);

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("hint");
        exception.Message.ShouldStartWith(Source_Resources.SourceHintRequired);
    }
}