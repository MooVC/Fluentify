namespace Fluentify.Console.Class;

using System.Collections.Immutable;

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
    /// Gets the request parameters.
    /// </summary>
    [Descriptor(Set = "WithParameter", Replace = "ReplaceParameters")]
    public ImmutableDictionary<string, string> Parameters { get; init; } = ImmutableDictionary<string, string>.Empty;

    /// <summary>
    /// Gets the requested path.
    /// </summary>
    public string Path { get; init; } = string.Empty;
}