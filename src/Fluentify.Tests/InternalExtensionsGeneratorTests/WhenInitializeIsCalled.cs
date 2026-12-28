namespace Fluentify.InternalExtensionsGeneratorTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenInitializeIsCalled
{
    [Test]
    public void GivenDefaultContextThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new InternalExtensionsGenerator().Initialize(default);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(InternalExtensionsGenerator_Resources.InitializeContextRequired);
    }
}