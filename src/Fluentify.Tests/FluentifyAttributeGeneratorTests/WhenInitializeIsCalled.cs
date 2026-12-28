namespace Fluentify.FluentifyAttributeGeneratorTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenInitializeIsCalled
{
    [Test]
    public void GivenDefaultContextThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new FluentifyAttributeGenerator().Initialize(default);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(AttributeGenerator_Resources.InitializeContextRequired);
    }
}