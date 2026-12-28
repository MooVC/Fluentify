namespace Fluentify.IgnoredReturnValueAnalyzerTests;

using static Fluentify.IgnoredReturnValueAnalyzer_Resources;

public sealed class WhenInitializeIsCalled
{
    [Test]
    public void GivenNullContextThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new IgnoredReturnValueAnalyzer().Initialize(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(InitializeContextRequired);
    }
}