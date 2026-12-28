namespace Fluentify.Console.Record.SimpleWithArrayTests;

public sealed class WhenWithAttributesIsCalled
{
    [Test]
    public void GivenNullValuesThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => new SimpleWithArray().WithAttributes(default(object[])!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("values");
        exception.Message.ShouldStartWith("A non-null argument is required.");
    }

    [Test]
    public void GivenAttributesThenTheValueIsApplied()
    {
        // Arrange
        object first = new();
        object second = new();
        object[] expected = [first, second];

        var original = new SimpleWithArray
        {
            Age = Random.Shared.Next(),
            Attributes = [first],
            Name = "Avery Brooks",
        };

        // Act
        SimpleWithArray actual = original.WithAttributes(second);

        // Assert
        actual.ShouldNotBeSameAs(original);
        actual.Age.ShouldBe(original.Age);
        actual.Attributes.ShouldBeEquivalentTo(expected);
        actual.Name.ShouldBe(original.Name);
    }

    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange
        SimpleWithArray? subject = default;

        // Act
        Func<SimpleWithArray> act = () => subject!.WithAttributes(new object());

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }
}