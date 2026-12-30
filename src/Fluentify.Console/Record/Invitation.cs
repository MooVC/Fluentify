namespace Fluentify.Console.Record;

/// <summary>
/// An invitation that can return to an unanswered state.
/// </summary>
/// <param name="Recipient">The person invited.</param>
/// <param name="IsAccepted">Whether the recipient accepted, or null while unanswered.</param>
[Fluentify]
internal sealed partial record Invitation(
    string Recipient,
    [Shortcut("Accept", true)]
    [Shortcut("WithoutResponse")] bool? IsAccepted);