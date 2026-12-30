namespace Fluentify.Console.Class;

using System.Collections.Immutable;

[Fluentify]
internal sealed class SequenceProperties
{
    public int[] Array { get; init; } = [];

    [Descriptor(Replace = "ReplaceCollection", Clear = "ClearCollection")]
    public ICollection<int> Collection { get; init; } = [];

    public ImmutableHashSet<int> HashSet { get; init; } = [];

    public ImmutableArray<int> ImmutableArray { get; init; } = [];

    [Descriptor(Replace = "ReplaceImmutableList", Clear = "ClearImmutableList")]
    public ImmutableList<int> ImmutableList { get; init; } = [];

    [Descriptor(Replace = "ReplaceLabels", Clear = "ClearLabels")]
    public HashSet<string> Labels { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [Descriptor(Replace = "ReplaceLinks", Clear = "ClearLinks")]
    public LinkedList<string?> Links { get; init; } = new();

    [Descriptor(Replace = "ReplaceList", Clear = "ClearList")]
    public IList<int> List { get; init; } = [];

    [Descriptor(Replace = "ReplaceNames", Clear = "ClearNames")]
    public SortedSet<string> Names { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [Descriptor(Replace = "ReplaceRows", Clear = "ClearRows")]
    public int[]?[] Rows { get; init; } = [];

    [Descriptor(Replace = "ReplaceSeeded", Clear = "ClearSeeded")]
    public SeededCollection Seeded { get; init; } = SeededCollection.Shared;

    [Descriptor(Replace = "ReplaceSortedSet", Clear = "ClearSortedSet")]
    public ImmutableSortedSet<int> SortedSet { get; init; } = [];
}