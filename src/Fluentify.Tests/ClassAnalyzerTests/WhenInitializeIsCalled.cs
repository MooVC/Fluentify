namespace Fluentify.ClassAnalyzerTests;

public sealed class WhenInitializeIsCalled
{
    [Test]
    public void GivenNullContextThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new ClassAnalyzer().Initialize(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(Analyzer_Resources.InitializeContextRequired);
    }
}