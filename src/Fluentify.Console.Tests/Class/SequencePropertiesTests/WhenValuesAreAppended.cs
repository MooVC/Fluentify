namespace Fluentify.Console.Class.SequencePropertiesTests;

public sealed class WhenValuesAreAppended
{
    [Test]
    public void GivenCollectionAndListInterfacesThenDuplicatesArePreservedInOrder()
    {
        // Arrange
        var original = new SequenceProperties
        {
            Collection = [2, 1, 2],
            List = [2, 1, 2],
        };
        int[] expected = [2, 1, 2, 1, 3, 3];

        // Act
        SequenceProperties actual = original
            .WithCollection(1, 3, 3)
            .WithList(1, 3, 3);

        // Assert
        actual.Collection
            .ToArray()
            .ShouldBe(expected);
        actual.List
            .ToArray()
            .ShouldBe(expected);
        original.Collection
            .ToArray()
            .ShouldBe(new[] { 2, 1, 2 });
        original.List
            .ToArray()
            .ShouldBe(new[] { 2, 1, 2 });
    }

    [Test]
    public void GivenArraysAndImmutableListsThenDuplicatesArePreservedInOrder()
    {
        // Arrange
        var original = new SequenceProperties
        {
            Array = [2, 1, 2],
            ImmutableArray = [2, 1, 2],
            ImmutableList = [2, 1, 2],
        };
        int[] expected = [2, 1, 2, 1, 3, 3];

        // Act
        SequenceProperties actual = original
            .WithArray(1, 3, 3)
            .WithImmutableArray(1, 3, 3)
            .WithImmutableList(1, 3, 3);

        // Assert
        actual.Array.ShouldBe(expected);
        actual.ImmutableArray
            .ToArray()
            .ShouldBe(expected);
        actual.ImmutableList
            .ToArray()
            .ShouldBe(expected);
    }

    [Test]
    public void GivenImmutableSetsThenOnlyDistinctValuesAreKept()
    {
        // Arrange
        var original = new SequenceProperties
        {
            HashSet = [2, 1],
            SortedSet = [2, 1],
        };
        int[] expected = [1, 2, 3];

        // Act
        SequenceProperties actual = original
            .WithHashSet(1, 3, 3)
            .WithSortedSet(1, 3, 3);

        // Assert
        actual.HashSet
            .Order()
            .ToArray()
            .ShouldBe(expected);
        actual.SortedSet
            .ToArray()
            .ShouldBe(expected);
    }
}