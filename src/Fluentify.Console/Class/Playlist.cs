namespace Fluentify.Console.Class;

using System.Collections.Immutable;

/// <summary>
/// A playlist whose tracks and tags can be appended, replaced or cleared.
/// </summary>
[Fluentify]
internal sealed class Playlist
{
    /// <summary>
    /// Gets the name of the playlist.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Gets the tags used to filter playlists.
    /// </summary>
    [Descriptor(Clear = "ClearTags", Replace = "ReplaceTags")]
    public ImmutableHashSet<string> Tags { get; init; } = ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the track identifiers in playback order.
    /// </summary>
    [Descriptor("Including", Clear = "ClearTracks", Replace = "ReplaceTracks")]
    public int[] Tracks { get; init; } = [];
}