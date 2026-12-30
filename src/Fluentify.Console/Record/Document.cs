namespace Fluentify.Console.Record;

using System.Collections.Immutable;

/// <summary>
/// A document whose metadata entries can have an unspecified value.
/// </summary>
/// <param name="Name">The document name.</param>
/// <param name="Metadata">Optional metadata indexed by key.</param>
[Fluentify]
internal sealed partial record Document(
    string Name,
    [Descriptor("WithMetadata", Set = "WithEntry", Remove = "WithoutEntry", Replace = "ReplaceMetadata", Clear = "ClearMetadata")]
    ImmutableSortedDictionary<string, string?>? Metadata = default);