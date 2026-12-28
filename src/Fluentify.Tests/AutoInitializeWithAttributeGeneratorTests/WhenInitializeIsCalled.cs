namespace Fluentify.AutoInitializeWithAttributeGeneratorTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenInitializeIsCalled
{
    [Test]
    public void GivenDefaultContextThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new AutoInitializeWithAttributeGenerator().Initialize(default);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(AutoInitializeWithAttributeGenerator_Resources.InitializeContextRequired);
    }
}