namespace Fluentify.ShortcutAttributeGeneratorTests;

using Light.GuardClauses.Exceptions;
using static Fluentify.ShortcutAttributeGenerator_Resources;

public sealed class WhenInitializeIsCalled
{
    [Test]
    public void GivenDefaultContextThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new ShortcutAttributeGenerator().Initialize(default);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(InitializeContextRequired);
    }
}