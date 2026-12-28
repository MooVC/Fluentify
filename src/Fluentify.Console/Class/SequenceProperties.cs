namespace Fluentify.Console.Class;

using System.Collections.Immutable;

[Fluentify]
internal sealed class SequenceProperties
{
    public int[] Array { get; init; } = [];

    public ICollection<int> Collection { get; init; } = [];

    public ImmutableHashSet<int> HashSet { get; init; } = [];

    public ImmutableArray<int> ImmutableArray { get; init; } = [];

    public ImmutableList<int> ImmutableList { get; init; } = [];

    public IList<int> List { get; init; } = [];

    public ImmutableSortedSet<int> SortedSet { get; init; } = [];
}