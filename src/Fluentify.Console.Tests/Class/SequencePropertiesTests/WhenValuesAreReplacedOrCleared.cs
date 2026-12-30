namespace Fluentify.Console.Class.SequencePropertiesTests;

using System.Collections.Immutable;

public sealed class WhenValuesAreReplacedOrCleared
{
    [Test]
    public void GivenASeededCollectionWithASharedFactoryThenReplacementAndClearingUseFreshEmptyInstances()
    {
        // Arrange
        var original = new SequenceProperties();

        // Act
        SequenceProperties replaced = original.ReplaceSeeded(2, 3);
        SequenceProperties cleared = original.ClearSeeded();

        // Assert
        original.Seeded.ShouldBeSameAs(SeededCollection.Shared);
        original.Seeded.ShouldBe(new[] { 1 });
        replaced.Seeded.ShouldBe(new[] { 2, 3 });
        cleared.Seeded.ShouldBeEmpty();
    }

    [Test]
    public void GivenListsAndCollectionInterfacesThenTheNewSequencesKeepOrderAndDuplicates()
    {
        // Arrange
        var original = new SequenceProperties { Collection = [1], List = [2], ImmutableList = [3] };
        int[] values = [5, 4, 5];

        // Act
        SequenceProperties replaced = original
            .ReplaceCollection(values)
            .ReplaceList(values)
            .ReplaceImmutableList(values);
        SequenceProperties cleared = replaced
            .ClearCollection()
            .ClearList()
            .ClearImmutableList();
        values[0] = 0;

        // Assert
        int[] expected = [5, 4, 5];
        replaced.Collection.ShouldBe(expected);
        replaced.List.ShouldBe(expected);
        replaced.ImmutableList.ShouldBe(expected);
        cleared.Collection.ShouldBeEmpty();
        cleared.List.ShouldBeEmpty();
        cleared.ImmutableList.ShouldBeEmpty();
        original.Collection.ShouldBe(new[] { 1 });
        original.List.ShouldBe(new[] { 2 });
        original.ImmutableList.ShouldBe(new[] { 3 });
    }

    [Test]
    public void GivenAnImmutableSortedSetThenItsOrderingIsPreserved()
    {
        // Arrange
        var comparer = Comparer<int>.Create((left, right) => right.CompareTo(left));
        var original = new SequenceProperties { SortedSet = ImmutableSortedSet.Create(comparer, 1) };

        // Act
        SequenceProperties replaced = original.ReplaceSortedSet(2, 3, 2);
        SequenceProperties cleared = replaced.ClearSortedSet();

        // Assert
        original.SortedSet.ShouldBe(new[] { 1 });
        replaced.SortedSet.ShouldBe(new[] { 3, 2 });
        cleared.SortedSet.ShouldBeEmpty();
        cleared.SortedSet.KeyComparer.ShouldBeSameAs(comparer);
    }

    [Test]
    public void GivenMutableSetsThenTheOriginalComparersDetermineUniqueness()
    {
        // Arrange
        var original = new SequenceProperties();
        string[] values = ["Name", "NAME"];

        // Act
        SequenceProperties replaced = original
            .ReplaceLabels(values)
            .ReplaceNames(values);
        SequenceProperties cleared = replaced
            .ClearLabels()
            .ClearNames();

        // Assert
        original.Labels.ShouldBeEmpty();
        original.Names.ShouldBeEmpty();
        replaced.Labels.Count.ShouldBe(1);
        replaced.Names.Count.ShouldBe(1);
        cleared.Labels.ShouldBeEmpty();
        cleared.Names.ShouldBeEmpty();
        cleared.Labels.Comparer.ShouldBeSameAs(original.Labels.Comparer);
        cleared.Names.Comparer.ShouldBeSameAs(original.Names.Comparer);
    }
}