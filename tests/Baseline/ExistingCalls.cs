using Fluentify;

internal static class ExistingCalls
{
    internal static void Record(string path)
    {
        var settings = new Preferences { Name = "before" };
        Preferences configured = settings
            .Named("after")
            .WithLabels("new")
            .Enable();
        var note = new Note();
        Note text = note.WithData(value => "text");
        Note number = note.WithData("seed", value => 42);

        string[] results =
        [
            $"original={settings.Name},{settings.IsEnabled},{string.Join(",", settings.Labels)}",
            $"updated={configured.Name},{configured.IsEnabled},{string.Join(",", configured.Labels)}",
            $"dispatch={text.Data},{number.Data},{note.Data}",
            .. Append<string>(),
            .. Append<int>(),
        ];

        File.WriteAllLines(path, results);
    }

    private static IEnumerable<string> Append<T>()
    {
        var settings = Create(default(Cell<T>));
        var direct = settings.Append(1, true);
        var intermediate = settings.WithCount(3);
        var local = intermediate.Append(1, true);
        var chained = settings
            .WithCount(3)
            .Append(1, true);
        var conditional = settings
            ?.WithCount(3)
            ?.Append(1, true);
        var explicitCall = BagExtensions.Append(settings!, 1, true);
        var coalesced = (intermediate ?? settings!).Append(1, true);
        var numeric = new Bag<int>().Append((short)1, (char)2);

        yield return Describe(settings!);
        yield return Describe(direct);
        yield return Describe(local);
        yield return Describe(chained);
        yield return Describe(conditional!);
        yield return Describe(explicitCall);
        yield return Describe(coalesced);
        yield return Describe(numeric);
    }

    private static Bag<T> Create<T>(T value)
        where T : struct => new();

    private static string Describe<T>(Bag<T> bag)
        where T : struct => $"{bag.Count}:{string.Join(",", bag.Items)}";
}

internal readonly record struct Cell<T>(int Value)
{
    public static implicit operator Cell<T>(int value) => new(value);

    public static implicit operator Cell<T>(bool value) => new(value ? 2 : 0);
}

[Fluentify]
internal sealed class Bag<T>
    where T : struct
{
    public int Count { get; set; }

    [Descriptor("Append")]
    public T[] Items { get; set; } = [];
}

[Fluentify]
internal sealed class Preferences
{
    [Shortcut("Enable", true)]
    public bool IsEnabled { get; set; }

    public string[] Labels { get; set; } = ["old"];

    [Descriptor("Named")]
    public string Name { get; set; } = string.Empty;
}

[Fluentify]
internal sealed class Note
{
    public dynamic Data { get; set; } = "before";

    public Note WithData(string data) => new() { Data = $"string:{Data}:{data}" };

    public Note WithData(object data) => new() { Data = $"object:{Data}:{data}" };
}