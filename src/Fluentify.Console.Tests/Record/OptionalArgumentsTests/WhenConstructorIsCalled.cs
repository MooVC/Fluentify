namespace Fluentify.Console.Record.OptionalArgumentsTests;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public void GivenOnlyOptionalParametersThenTheDeclaredDefaultsAreUsed()
    {
        // Arrange
        const int RetryCount = 3;
        const string Message = "Retry \"now\"\n";

        // Act
        OptionalArguments actual = Create<OptionalArguments>();

        // Assert
        actual.RetryCount.ShouldBe(RetryCount);
        actual.Message.ShouldBe(Message);
        actual.Day.ShouldBe(DayOfWeek.Monday);
    }

    private static T Create<T>()
        where T : new()
    {
        return new T();
    }
}