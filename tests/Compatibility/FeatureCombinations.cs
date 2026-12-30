using Fluentify;

internal static class FeatureCombinations
{
    internal static void Verify()
    {
        IEnumerable<TagUpdate> updates =
            from comparer in new[] { StringComparer.Ordinal, StringComparer.OrdinalIgnoreCase }
            from key in new[] { "Code", "code" }
            from value in new int?[] { default, 2 }
            select new TagUpdate(comparer, key, value);

        foreach (TagUpdate update in updates)
        {
            VerifyCart(update);
            VerifyOrder(false, update);
            VerifyOrder(37, update);
        }
    }

    private static void VerifyCart(TagUpdate update)
    {
        var original = new Cart { Tags = new(update.Comparer) };
        Cart first = original
            .AddLine(5, "first")
            .Tag("Code", 1);
        Cart second = first
            .Unmark()
            .Tag(update.Key, update.Value)
            .AddLine(7, "second");
        Cart replaced = second
            .Untag(update.Key)
            .ReplaceLines(second.Lines.Last());
        Cart cleared = replaced
            .ClearLines()
            .Marked("restored");

        VerifyCopies(original.Lines, first.Lines, second.Lines, replaced.Lines, cleared.Lines);
        VerifyTags(update, original.Tags, first.Tags, second.Tags, replaced.Tags, cleared.Tags);

        bool valid = original.Flag == "initial"
            && first.Flag == "initial"
            && second.Flag == default
            && replaced.Flag == default
            && cleared.Flag == "restored";

        if (!valid)
        {
            throw new InvalidOperationException("The class shortcut changed the wrong snapshot.");
        }
    }

    private static void VerifyOrder<T>(T flag, TagUpdate update)
        where T : struct
    {
        var original = new Order<T> { Flag = flag, Tags = new(update.Comparer) };
        Order<T> first = original
            .Tag("Code", 1)
            .AddLine(5, "first");
        Order<T> second = first
            .AddLine(7, "second")
            .Tag(update.Key, update.Value)
            .Unmark();
        Order<T> replaced = second
            .ReplaceLines(second.Lines.Last())
            .Untag(update.Key);
        Order<T> cleared = replaced
            .Marked(flag)
            .ClearLines();

        VerifyCopies(original.Lines, first.Lines, second.Lines, replaced.Lines, cleared.Lines);
        VerifyTags(update, original.Tags, first.Tags, second.Tags, replaced.Tags, cleared.Tags);
        bool valid = original.Flag.Equals(flag)
            && first.Flag.Equals(flag)
            && !second.Flag.HasValue
            && !replaced.Flag.HasValue
            && cleared.Flag.Equals(flag);

        if (!valid)
        {
            throw new InvalidOperationException("The record shortcut changed the wrong snapshot.");
        }
    }

    private static void VerifyCopies(
        IReadOnlyList<Line> original,
        IReadOnlyList<Line> first,
        IReadOnlyList<Line> second,
        IReadOnlyList<Line> replaced,
        IReadOnlyList<Line> cleared)
    {
        bool valid = original.Count == 0
            && first is [{ Quantity: 5, Text: "first" }]
            && second is [{ Quantity: 5, Text: "first" }, { Quantity: 7, Text: "second" }]
            && replaced is [{ Quantity: 7, Text: "second" }]
            && cleared.Count == 0;

        if (!valid)
        {
            throw new InvalidOperationException("A collection update changed the wrong lines or mutated a previous snapshot.");
        }
    }

    private static void VerifyTags(
        TagUpdate update,
        Dictionary<string, int?> original,
        Dictionary<string, int?> first,
        Dictionary<string, int?> second,
        Dictionary<string, int?> replaced,
        Dictionary<string, int?> cleared)
    {
        bool sameKey = update.Comparer.Equals("Code", update.Key);
        int remaining = sameKey ? 0 : 1;
        bool valid = original.Count == 0
            && first.Count == 1
            && first["Code"] == 1
            && second.Count == remaining + 1
            && second[update.Key] == update.Value
            && replaced.Count == remaining
            && cleared.Count == remaining
            && !cleared.ContainsKey(update.Key)
            && (sameKey || cleared["Code"] == 1)
            && cleared.Comparer == original.Comparer;

        if (!valid)
        {
            throw new InvalidOperationException("A dictionary update lost its comparer, nullable value or original entries.");
        }
    }

    private sealed record TagUpdate(StringComparer Comparer, string Key, int? Value);
}

[Fluentify]
internal sealed class Line
{
    [Descriptor("Counted")]
    public int Quantity { get; init; }

    [Descriptor("Named")]
    public string Text { get; init; } = string.Empty;
}

[Fluentify]
internal sealed class Cart
{
    [Hide, Descriptor("Marked"), Shortcut("Unmark")]
    public string? Flag { get; init; } = "initial";

    [Descriptor("Add", Replace = "ReplaceLines", Clear = "ClearLines")]
    [Shortcut("AddLine", Parameters = new[] { nameof(Line.Quantity), nameof(Line.Text) })]
    public Line[] Lines { get; init; } = [];

    [Descriptor(Set = "Tag", Remove = "Untag")]
    public Dictionary<string, int?> Tags { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

[Fluentify]
internal sealed partial record Order<T>
    where T : struct
{
    [Descriptor("Marked"), Shortcut("Unmark")]
    public T? Flag { get; init; }

    [Descriptor("Add", Replace = "ReplaceLines", Clear = "ClearLines")]
    [Shortcut("AddLine", Parameters = new[] { nameof(Line.Quantity), nameof(Line.Text) })]
    public List<Line> Lines { get; init; } = [];

    [Descriptor(Set = "Tag", Remove = "Untag")]
    public Dictionary<string, int?> Tags { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}