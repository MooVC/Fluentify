using System.Collections.Immutable;
using Fluentify;

ExistingCalls.Record(args.Single());
FeatureCombinations.Verify();

var original = new Settings();
Settings updated = original
    .WithRetryCount(3)
    .Enable()
    .ClearMessage();

bool wasUpdated = updated.RetryCount == 3
    && updated.IsEnabled
    && updated.Message == string.Empty;

if (!wasUpdated)
{
    throw new InvalidOperationException("The generated updates did not apply the requested values.");
}

Settings configured = original.Enable(policy => policy.WithDelay(5));

if (!configured.IsEnabled || configured.Policy.Delay != 5)
{
    throw new InvalidOperationException("The configured shortcut did not enable the settings and update the policy.");
}

Settings replaced = original
    .WithHeader("Accept", "text/plain")
    .WithHeader("accept", "application/json");
Settings removed = replaced.WithoutHeader("ACCEPT");
bool headersUpdated = original.Headers.Count == 0
    && replaced.Headers.Count == 1
    && replaced.Headers["Accept"] == "application/json"
    && removed.Headers.Count == 0
    && removed.Headers.KeyComparer == original.Headers.KeyComparer;

if (!headersUpdated)
{
    throw new InvalidOperationException("Dictionary updates did not preserve the source and key comparer.");
}

bool wasChanged = original.RetryCount != 0
    || original.IsEnabled
    || original.Message != "Pending"
    || original.Policy.Delay != 0;

if (wasChanged)
{
    throw new InvalidOperationException("The generated updates changed the original settings.");
}

[Fluentify]
internal sealed record RetryPolicy(int Delay = 0);

[Fluentify]
internal sealed class Settings
{
    [Descriptor(Set = "WithHeader", Remove = "WithoutHeader")]
    public ImmutableDictionary<string, string> Headers { get; set; } = ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase);

    [Hide]
    public RetryPolicy Policy { get; set; } = new();

    public int RetryCount { get; set; }

    [Shortcut("Enable", true)]
    [Shortcut("Enable", true, Configure = nameof(Policy))]
    public bool IsEnabled { get; set; }

    [Shortcut("ClearMessage", nameof(string.Empty))]
    public string Message { get; set; } = "Pending";
}