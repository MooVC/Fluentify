namespace Fluentify.FluentifyAttributeGeneratorTests;

using Light.GuardClauses.Exceptions;
using static Fluentify.AttributeGenerator_Resources;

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
        exception.Message.ShouldStartWith(InitializeContextRequired);
    }
}