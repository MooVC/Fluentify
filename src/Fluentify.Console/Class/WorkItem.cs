namespace Fluentify.Console.Class;

/// <summary>
/// A work item whose description can be empty or absent.
/// </summary>
[Fluentify]
internal sealed class WorkItem
{
    /// <summary>
    /// Gets the optional description of the work.
    /// </summary>
    [Descriptor("DescribedAs")]
    [Shortcut("WithEmptyDescription", nameof(string.Empty))]
    [Shortcut("WithoutDescription")]
    public string? Description { get; init; }

    /// <summary>
    /// Gets the title of the work item.
    /// </summary>
    public string Title { get; init; } = string.Empty;
}