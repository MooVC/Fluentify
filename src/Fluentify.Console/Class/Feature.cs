namespace Fluentify.Console.Class;

/// <summary>
/// Demonstrates how a single shortcut can select a feature kind and configure its mutation.
/// </summary>
[Fluentify]
public sealed class Feature
{
    /// <summary>
    /// Gets the change made by this feature.
    /// </summary>
    [Descriptor("Changes")]
    [Hide]
    public Mutation Mutation { get; internal set; } = new();

    /// <summary>
    /// Gets the kind of operation performed by this feature.
    /// </summary>
    [Descriptor("OfType")]
    [Hide]
    [Shortcut("IsMutational", nameof(FeatureKind.Mutational), Configure = nameof(Mutation))]
    public FeatureKind Type { get; internal set; }
}