namespace Fluentify.Console.Class.OrderTests;

public sealed class WhenIncludingIsCalled
{
    [Test]
    public void GivenCollectionUpdatesAndShortcutsThenEachKeepsItsOwnBehaviour()
    {
        // Arrange
        const string ProductCode = "BOOK-001";
        var line = new OrderLine { ProductCode = "PEN-001" };
        var original = new Order();

        // Act
        Order replaced = original
            .Including(ProductCode, 2)
            .ReplaceLines(line);
        Order appended = replaced
            .ClearLines()
            .WithLine(ProductCode, 3, "Notebook")
            .Including(ProductCode, 4);

        // Assert
        original.Lines.IsEmpty.ShouldBeTrue();
        replaced.Lines.Length.ShouldBe(1);
        replaced.Lines[0].ShouldBeSameAs(line);
        appended.Lines.Length.ShouldBe(2);
        appended.Lines[0].Description.ShouldBe("Notebook");
        appended.Lines[1].Quantity.ShouldBe(4);
    }

    [Test]
    public void GivenAShortcutSharingTheDescriptorThenBothOverloadsAppendEquivalentLines()
    {
        // Arrange
        const string ProductCode = "BOOK-001";
        const int Quantity = 2;
        var original = new Order();

        // Act
        Order updated = original
            .Including(line => line
                .IdentifiedBy(ProductCode)
                .InQuantity(Quantity))
            .Including(productCode: ProductCode, quantity: Quantity);

        // Assert
        original.Lines.IsEmpty.ShouldBeTrue();
        updated.Lines.Length.ShouldBe(2);
        updated.Lines[1].ProductCode.ShouldBe(updated.Lines[0].ProductCode);
        updated.Lines[1].Quantity.ShouldBe(updated.Lines[0].Quantity);
        updated.Lines[1].Description.ShouldBe(string.Empty);
    }
}