namespace Fluentify.Console.Class.GlobalClassTests;

public sealed class WhenWithAttributesIsCalled
{
    [Test]
    public void GivenAttributesThenTheValueIsApplied()
    {
        // Arrange
        object[] attributes = [new()];

        var original = new GlobalClass
        {
            Age = Random.Shared.Next(),
            Attributes = [],
            Name = "Avery Brooks",
        };

        // Act
        GlobalClass actual = original.WithAttributes(attributes);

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
        GlobalClass? subject = default;

        // Act
        Func<GlobalClass> act = () => subject!.WithAttributes(new object());

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }
}