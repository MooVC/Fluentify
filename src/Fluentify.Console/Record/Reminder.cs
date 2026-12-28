namespace Fluentify.Console.Record;

/// <summary>
/// A positional record with shortcuts for common reminder settings.
/// </summary>
/// <param name="Day">The day on which the reminder runs.</param>
/// <param name="IsEnabled">Whether the reminder is active.</param>
/// <param name="Message">The text shown when the reminder runs.</param>
[Fluentify]
internal sealed partial record Reminder(
    [Shortcut("OnFriday", DayOfWeek.Friday)] DayOfWeek Day,
    [Shortcut("Disable", false)]
    [Shortcut("Enable", true)] bool IsEnabled,
    [Shortcut("ClearMessage", nameof(string.Empty))]
    [Shortcut("ForBackup", "Back up \"C:\\Data\"\nVerify the copy.")]
    [Shortcut("ForDocumentation", "Attribute/**/")]
    [Shortcut("LabelEmpty", "Empty")]
    [Shortcut("UseNewLine", typeof(Environment), nameof(Environment.NewLine))] string Message);