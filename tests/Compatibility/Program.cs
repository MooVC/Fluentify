using Fluentify;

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
    [Hide]
    public RetryPolicy Policy { get; set; } = new();

    public int RetryCount { get; set; }

    [Shortcut("Enable", true)]
    [Shortcut("Enable", true, Configure = nameof(Policy))]
    public bool IsEnabled { get; set; }

    [Shortcut("ClearMessage", nameof(string.Empty))]
    public string Message { get; set; } = "Pending";
}