namespace Fluentify.ClassGeneratorTests;

using Light.GuardClauses.Exceptions;
using static Fluentify.FluentifyGenerator_Resources;

public sealed class WhenInitializeIsCalled
{
    [Test]
    public void GivenDefaultContextThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new ClassGenerator().Initialize(default);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(InitializeContextRequired);
    }
}