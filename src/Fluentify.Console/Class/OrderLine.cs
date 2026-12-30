namespace Fluentify.Console.Class;

/// <summary>
/// Describes a product and the quantity ordered.
/// </summary>
[Fluentify]
public sealed class OrderLine
{
    /// <summary>
    /// Gets the product description.
    /// </summary>
    [Descriptor("DescribedAs")]
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Gets the product code.
    /// </summary>
    [Descriptor("IdentifiedBy")]
    public string ProductCode { get; init; } = string.Empty;

    /// <summary>
    /// Gets the number of units ordered.
    /// </summary>
    [Descriptor("InQuantity")]
    public int Quantity { get; init; } = 1;
}