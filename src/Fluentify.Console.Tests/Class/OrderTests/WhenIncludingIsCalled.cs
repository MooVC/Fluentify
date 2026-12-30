namespace Fluentify.Console.Class.OrderTests;

public sealed class WhenIncludingIsCalled
{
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