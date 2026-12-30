namespace Fluentify.Console.Class;

/// <summary>
/// A request whose headers are matched without regard to case.
/// </summary>
[Fluentify]
internal sealed class Request
{
    /// <summary>
    /// Gets the request headers.
    /// </summary>
    [Descriptor("WithHeaders", Set = "WithHeader", Remove = "WithoutHeader", Replace = "ReplaceHeaders", Clear = "ClearHeaders")]
    public Dictionary<string, string> Headers { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the requested path.
    /// </summary>
    public string Path { get; init; } = string.Empty;
}