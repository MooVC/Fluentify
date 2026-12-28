namespace Fluentify.GenerationServicesTests;

public sealed class WhenGetServiceIsCalled
{
    [Test]
    public void GivenNullServiceTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => GenerationServices.Instance.GetService(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("serviceType");
        exception.Message.ShouldStartWith(GenerationServices_Resources.GetServiceServiceTypeRequired);
    }
}