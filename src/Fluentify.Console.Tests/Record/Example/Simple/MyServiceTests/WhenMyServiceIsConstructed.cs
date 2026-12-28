namespace Fluentify.Console.Record.Example.Simple.MyServiceTests;

using static Fluentify.Console.Record.Example.Simple.MyService_Resources;

public sealed class WhenMyServiceIsConstructed
{
    [Test]
    public void GivenNullConnectionStringThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Func<MyService> act = () => new MyService(default!, TimeSpan.FromSeconds(1));

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("connectionString");
        exception.Message.ShouldStartWith(ServiceConnectionStringRequired);
    }

    [Test]
    [Arguments("")]
    [Arguments("  ")]
    public void GivenBlankConnectionStringThenArgumentExceptionIsThrown(string connectionString)
    {
        // Arrange & Act
        Func<MyService> act = () => new MyService(connectionString, TimeSpan.FromSeconds(1));

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("connectionString");
        exception.Message.ShouldStartWith(ServiceConnectionStringRequired);
    }

    [Test]
    public void GivenTimeoutBelowOneSecondThenArgumentOutOfRangeExceptionIsThrown()
    {
        // Arrange & Act
        Func<MyService> act = () => new MyService("Example", TimeSpan.FromMilliseconds(999));

        // Assert
        ArgumentOutOfRangeException exception = act.ShouldThrow<ArgumentOutOfRangeException>();
        exception.ParamName.ShouldBe("timeout");
        exception.Message.ShouldStartWith(ServiceTimeoutTooShort);
    }

    [Test]
    public void GivenOneSecondTimeoutThenTheServiceIsConstructed()
    {
        // Arrange
        const string ConnectionString = "Example";
        var timeout = TimeSpan.FromSeconds(1);

        // Act
        var service = new MyService(ConnectionString, timeout);

        // Assert
        service.ConnectionString.ShouldBe(ConnectionString);
        service.Timeout.ShouldBe(timeout);
    }
}