namespace Fluentify.Console.Record.MixedArgumentsTests;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public void GivenRequiredAndOptionalParametersThenOnlyRequiredParametersUseTypeDefaults()
    {
        // Arrange
        const decimal Amount = 2.50m;

        // Act
        var actual = new MixedArguments();

        // Assert
        actual.Identifier.ShouldBe(default);
        actual.Enabled.ShouldBeTrue();
        actual.Amount.ShouldBe(Amount);
        actual.Description.ShouldBe("Pending");
    }
}