namespace Fluentify.Console.Record.SingleGenericTests;

public sealed class WhenWithAttributesIsCalled
{
    [Test]
    public void GivenAttributesThenTheValueIsApplied()
    {
        // Arrange
        List<int> attributes = [1, 2];

        var original = new SingleGeneric<List<int>>
        {
            Age = Random.Shared.Next(),
            Attributes = [],
            Name = "Avery Brooks",
        };

        // Act
        SingleGeneric<List<int>> actual = original.WithAttributes(attributes);

        // Assert
        actual.ShouldNotBeSameAs(original);
        actual.Age.ShouldBe(original.Age);
        actual.Attributes.ShouldBeEquivalentTo(attributes);
        actual.Name.ShouldBe(original.Name);
    }

    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange
        SingleGeneric<List<int>>? subject = default;

        // Act
        Func<SingleGeneric<List<int>>> act = () => subject!.WithAttributes([1, 2]);

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }
}