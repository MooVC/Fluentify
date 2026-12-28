namespace Fluentify.SourceTests;

using MooVC.Syntax;
using static Fluentify.Source_Resources;

public sealed class WhenSourceIsConstructed
{
    [Test]
    public void GivenNullContentThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => _ = new Source(default!, "Example");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("content");
        exception.Message.ShouldStartWith(SourceContentRequired);
    }

    [Test]
    public void GivenNullHintThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => _ = new Source(Snippet.Empty, default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("hint");
        exception.Message.ShouldStartWith(SourceHintRequired);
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
        exception.Message.ShouldStartWith(SourceHintRequired);
    }
}