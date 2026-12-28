namespace Fluentify.GenerationServicesTests;

using static Fluentify.GenerationServices_Resources;

public sealed class WhenGetServiceIsCalled
{
    [Test]
    public void GivenNullServiceTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => GenerationServices.Instance.GetService(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("serviceType");
        exception.Message.ShouldStartWith(GetServiceServiceTypeRequired);
    }
}