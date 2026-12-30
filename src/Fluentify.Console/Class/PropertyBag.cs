namespace Fluentify.Console.Class;

using System.Collections.Immutable;

/// <summary>
/// Stores application properties with different nullability requirements.
/// </summary>
/// <typeparam name="TValue">The type of a property value.</typeparam>
/// <typeparam name="TRequired">The type of a required value.</typeparam>
[Fluentify]
internal sealed class PropertyBag<TValue, TRequired>
    where TRequired : notnull
{
    /// <summary>
    /// Gets the attributes supplied at runtime.
    /// </summary>
    [Descriptor(Set = "WithAttribute", Replace = "ReplaceAttributes")]
    public Dictionary<dynamic, dynamic> Attributes { get; init; } = new();

    /// <summary>
    /// Gets the properties indexed by a runtime key.
    /// </summary>
    [Descriptor(Set = "WithProperty", Replace = "ReplaceProperties")]
    public ImmutableDictionary<dynamic, TValue> Properties { get; init; } = ImmutableDictionary<dynamic, TValue>.Empty;

    /// <summary>
    /// Gets the required values.
    /// </summary>
    [Descriptor(Set = "WithRequiredValue", Replace = "ReplaceRequiredValues")]
    public Dictionary<string, TRequired> RequiredValues { get; init; } = new();

    /// <summary>
    /// Gets the values indexed by name.
    /// </summary>
    [Descriptor(Set = "WithValue", Replace = "ReplaceValues")]
    public Dictionary<string, TValue> Values { get; init; } = new();
}