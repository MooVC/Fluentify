namespace Fluentify.DescriptorAttributeGeneratorTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenInitializeIsCalled
{
    [Test]
    public void GivenDefaultContextThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new DescriptorAttributeGenerator().Initialize(default);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(DescriptorAttributeGenerator_Resources.InitializeContextRequired);
    }
}