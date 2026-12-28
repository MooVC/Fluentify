namespace Fluentify.Console.Class;

/// <summary>
/// Offers named choices for a mutation while keeping the general setter internal.
/// </summary>
[Fluentify]
public sealed class Mutation
{
    /// <summary>
    /// Gets the name of the mutation.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Gets the kind of change made by this mutation.
    /// </summary>
    [Descriptor("OfType")]
    [Hide]
    [Shortcut("IsCreational", nameof(MutationKind.Creational))]
    [Shortcut("IsTransitional", nameof(MutationKind.Transitional))]
    public MutationKind Type { get; internal set; } = MutationKind.Transitional;
}