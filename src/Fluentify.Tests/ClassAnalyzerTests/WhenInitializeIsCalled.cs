namespace Fluentify.ClassAnalyzerTests;

using static Fluentify.Analyzer_Resources;

public sealed class WhenInitializeIsCalled
{
    [Test]
    public void GivenNullContextThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new ClassAnalyzer().Initialize(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(InitializeContextRequired);
    }
}