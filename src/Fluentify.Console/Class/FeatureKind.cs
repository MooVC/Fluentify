namespace Fluentify.Console.Class;

/// <summary>
/// Describes whether a feature changes state.
/// </summary>
public enum FeatureKind
{
    /// <summary>
    /// The feature reads state.
    /// </summary>
    NonMutational,

    /// <summary>
    /// The feature changes state.
    /// </summary>
    Mutational,
}