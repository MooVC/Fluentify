namespace Fluentify.Console.Class;

/// <summary>
/// A collection whose constructor and shared factory both supply an initial item.
/// </summary>
[AutoInitializeWith(nameof(Shared))]
internal sealed class SeededCollection
    : List<int>
{
    public SeededCollection()
    {
        Add(1);
    }

    public static SeededCollection Shared { get; } = new();
}