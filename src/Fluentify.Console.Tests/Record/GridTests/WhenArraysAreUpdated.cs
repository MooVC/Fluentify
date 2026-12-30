namespace Fluentify.Console.Record.GridTests;

public sealed class WhenArraysAreUpdated
{
    [Test]
    public void GivenARectangularArrayThenTheWholeValueIsAssigned()
    {
        // Arrange
        int[,] first = new int[1, 2];
        int[,] second = new int[2, 1];
        var original = new Grid<int>(first, []);

        // Act
        Grid<int> updated = original.WithCells(second);

        // Assert
        original.Cells.ShouldBeSameAs(first);
        updated.Cells.ShouldBeSameAs(second);
        updated.History.ShouldBeSameAs(original.History);
    }

    [Test]
    public void GivenAnArrayOfRectangularArraysThenOnlyTheOuterDimensionIsUpdated()
    {
        // Arrange
        int[,] first = new int[1, 2];
        int[,] second = new int[2, 1];
        var original = new Grid<int>(first, [first]);

        // Act
        Grid<int> appended = original.WithHistory(second);
        Grid<int> replaced = appended.ReplaceHistory(second);
        Grid<int> cleared = replaced.ClearHistory();

        // Assert
        original.History
            .ShouldHaveSingleItem()
            .ShouldBeSameAs(first);
        appended.History.Length.ShouldBe(2);
        appended.History[0].ShouldBeSameAs(first);
        appended.History[1].ShouldBeSameAs(second);
        replaced.History
            .ShouldHaveSingleItem()
            .ShouldBeSameAs(second);
        cleared.History.ShouldBeEmpty();
        cleared.Cells.ShouldBeSameAs(first);
    }
}