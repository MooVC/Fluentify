namespace Fluentify.Console.Record;

/// <summary>
/// A rectangular grid with an ordered history of previous grids.
/// </summary>
/// <typeparam name="T">The type of each cell.</typeparam>
/// <param name="Cells">The current grid.</param>
/// <param name="History">One rectangular grid per entry.</param>
[Fluentify]
internal sealed partial record Grid<T>(
    T[,] Cells,
    [Descriptor(Replace = "ReplaceHistory", Clear = "ClearHistory")] T[][,] History);