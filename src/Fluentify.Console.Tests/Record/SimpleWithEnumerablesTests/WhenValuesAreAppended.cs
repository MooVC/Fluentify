namespace Fluentify.Console.Record.SimpleWithEnumerablesTests;

public sealed class WhenValuesAreAppended
{
    [Test]
    public void GivenInitiallyNullSequenceWhenChainingCallsThenEachOccurrenceIsAppended()
    {
        // Arrange
        var original = new SimpleWithEnumerables();

        // Act
        SimpleWithEnumerables actual = original
            .WithNumbers(2, 2)
            .WithNumbers(1, 2)
            .WithNumbers(1);

        // Assert
        actual.Numbers!
            .ToArray()
            .ShouldBe(new[] { 2, 2, 1, 2, 1 });
        original.Numbers.ShouldBeNull();
    }

    [Test]
    public void GivenEnumerableAndReadOnlySequencesThenDuplicatesArePreservedInOrder()
    {
        // Arrange
        var original = new SimpleWithEnumerables
        {
            Attributes = [2, 1, 2],
            Names = ["b", "a", "b"],
            Numbers = [2, 1, 2],
        };

        // Act
        SimpleWithEnumerables actual = original
            .WithAttributes(1, 3, 3)
            .WithNames("a", "c", "c")
            .WithNumbers(1, 3, 3);

        // Assert
        actual.Attributes!
            .ToArray()
            .ShouldBe(new object[] { 2, 1, 2, 1, 3, 3 });
        actual.Names!
            .ToArray()
            .ShouldBe(new[] { "b", "a", "b", "a", "c", "c" });
        actual.Numbers!
            .ToArray()
            .ShouldBe(new[] { 2, 1, 2, 1, 3, 3 });
        original.Numbers
            .ToArray()
            .ShouldBe(new[] { 2, 1, 2 });
    }
}