namespace Fluentify.Console.Class.OrderTests;

public sealed class WhenWithLineIsCalled
{
    private const string Description = "Notebook";
    private const string ProductCode = "BOOK-001";
    private const int Quantity = 2;

    [Test]
    public void GivenAnExistingLineThenEachCallAppendsOneLineToANewOrder()
    {
        // Arrange
        var existing = new OrderLine { ProductCode = "PEN-001" };
        var original = new Order { Lines = [existing] };

        // Act
        Order updated = original.WithLine(ProductCode, Quantity, Description);
        Order repeated = updated.WithLine(ProductCode, Quantity, Description);

        // Assert
        original.Lines.Length.ShouldBe(1);
        updated.ShouldNotBeSameAs(original);
        updated.Lines.Length.ShouldBe(2);
        repeated.ShouldNotBeSameAs(updated);
        repeated.Lines.Length.ShouldBe(3);
        repeated.Lines[0].ShouldBeSameAs(existing);
        repeated.Lines[1].ShouldBeSameAs(updated.Lines[1]);
        repeated.Lines[2].ShouldNotBeSameAs(updated.Lines[1]);
        repeated.Lines[2].ProductCode.ShouldBe(ProductCode);
        repeated.Lines[2].Quantity.ShouldBe(Quantity);
        repeated.Lines[2].Description.ShouldBe(Description);
    }

    [Test]
    [Arguments("subject")]
    [Arguments("productCode")]
    [Arguments("description")]
    public void GivenAMissingArgumentThenTheGuardIdentifiesTheArgument(string missing)
    {
        // Arrange
        Order subject = missing == nameof(subject) ? default! : new Order();
        string productCode = missing == nameof(productCode) ? default! : ProductCode;
        string description = missing == nameof(description) ? default! : Description;

        // Act
        Func<Order> act = () => subject.WithLine(productCode, Quantity, description);

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(missing);
    }
}