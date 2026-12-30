namespace Fluentify.Console.Class;

using System.Collections.Immutable;

/// <summary>
/// Demonstrates shortcuts that append a line to an order.
/// </summary>
[Fluentify]
public sealed class Order
{
    /// <summary>
    /// Gets the lines in the order they were added.
    /// </summary>
    [Descriptor("Including", Replace = "ReplaceLines", Clear = "ClearLines")]
    [Shortcut("Including", Parameters = new[] { nameof(OrderLine.ProductCode), nameof(OrderLine.Quantity) })]
    [Shortcut("WithLine", Parameters = new[] { nameof(OrderLine.ProductCode), nameof(OrderLine.Quantity), nameof(OrderLine.Description) })]
    public ImmutableArray<OrderLine> Lines { get; init; } = [];
}