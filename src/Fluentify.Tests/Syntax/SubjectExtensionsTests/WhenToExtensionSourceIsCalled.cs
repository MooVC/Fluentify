namespace Fluentify.Syntax.SubjectExtensionsTests;

using static Fluentify.Syntax.SubjectExtensions_Resources;

public sealed class WhenToExtensionSourceIsCalled
{
    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SubjectExtensions.ToExtensionSource(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("subject");
        exception.Message.ShouldStartWith(ToExtensionSourceSubjectRequired);
    }

    [Test]
    public void GivenNullMethodsThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SubjectExtensions.ToExtensionSource(new(), null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("methods");
        exception.Message.ShouldStartWith(ToExtensionSourceMethodsRequired);
    }
}