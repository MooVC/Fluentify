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

if (original.RetryCount != 0 || original.IsEnabled || original.Message != "Pending")
{
    throw new InvalidOperationException("The generated updates changed the original settings.");
}

[Fluentify]
internal sealed class Settings
{
    public int RetryCount { get; set; }

    [Shortcut("Enable", true)]
    public bool IsEnabled { get; set; }

    [Shortcut("ClearMessage", nameof(string.Empty))]
    public string Message { get; set; } = "Pending";
}