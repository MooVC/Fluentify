namespace Fluentify.Console.Class.SequencePropertiesTests;

public sealed class WhenNestedCollectionsAreUpdated
{
    [Test]
    public void GivenAJaggedArrayThenUpdatesPreserveTheIndividualRows()
    {
        // Arrange
        int[] first = [1, 2];
        int[] second = [3];
        var original = new SequenceProperties { Rows = [first] };

        // Act
        SequenceProperties appended = original.WithRows(second, default);
        SequenceProperties replaced = appended.ReplaceRows(second, first);
        SequenceProperties cleared = replaced.ClearRows();

        // Assert
        original.Rows
            .ShouldHaveSingleItem()
            .ShouldBeSameAs(first);
        appended.Rows.Length.ShouldBe(3);
        appended.Rows[0].ShouldBeSameAs(first);
        appended.Rows[1].ShouldBeSameAs(second);
        appended.Rows[2].ShouldBeNull();
        replaced.Rows.Length.ShouldBe(2);
        replaced.Rows[0].ShouldBeSameAs(second);
        replaced.Rows[1].ShouldBeSameAs(first);
        cleared.Rows.ShouldBeEmpty();
    }

    [Test]
    public void GivenALinkedListThenUpdatesPreserveOrderAndDuplicates()
    {
        // Arrange
        const string First = "first";
        const string Second = "second";
        var original = new SequenceProperties { Links = new LinkedList<string?>([First, default]) };

        // Act
        SequenceProperties appended = original.WithLinks(default, Second);
        SequenceProperties replaced = appended.ReplaceLinks(Second, Second);
        SequenceProperties cleared = replaced.ClearLinks();

        // Assert
        original.Links.ShouldBe(new string?[] { First, default });
        appended.Links.ShouldBe(new string?[] { First, default, default, Second });
        replaced.Links.ShouldBe(new string?[] { Second, Second });
        cleared.Links.ShouldBeEmpty();
    }
}