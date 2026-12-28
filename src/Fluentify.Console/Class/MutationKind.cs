namespace Fluentify.Console.Class;

/// <summary>
/// Defines the available mutations using a static field and a static property.
/// </summary>
public sealed class MutationKind
{
    /// <summary>
    /// A mutation that creates an entity.
    /// </summary>
    public static readonly MutationKind Creational = new();

    private MutationKind()
    {
    }

    /// <summary>
    /// Gets the kind of mutation that changes an existing entity.
    /// </summary>
    public static MutationKind Transitional { get; } = new();
}