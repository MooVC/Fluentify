namespace Fluentify.Console.Record;

/// <summary>
/// A positional record with both required and optional arguments.
/// </summary>
[Fluentify]
internal sealed partial record MixedArguments(int Identifier, bool Enabled = true, decimal Amount = 2.50m)
{
    public string Description { get; init; } = "Pending";
}