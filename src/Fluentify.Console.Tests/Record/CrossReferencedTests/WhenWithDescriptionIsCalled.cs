namespace Fluentify.Console.Record.CrossReferencedTests;

public sealed class WhenWithDescriptionIsCalled
{
    [Test]
    [Arguments("Cross Referenced")]
    [Arguments("")]
    [Arguments(" ")]
    public void GivenADescriptionThenTheValueIsApplied(string description)
    {
        // Arrange
        var original = new CrossReferenced
        {
            Description = "Cross Referenced",
            Simple = new(),
        };

        // Act
        CrossReferenced actual = original.WithDescription(description);

        // Assert
        actual.ShouldNotBeSameAs(original);
        actual.Description.ShouldBe(description);
        actual.Simple.ShouldBe(original.Simple);
    }

    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange
        CrossReferenced? subject = default;

        // Act
        Func<CrossReferenced> act = () => subject!.WithDescription("Cross Referenced");

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }
}