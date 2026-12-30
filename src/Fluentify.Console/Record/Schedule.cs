namespace Fluentify.Console.Record;

using System.Collections.Immutable;

/// <summary>
/// A schedule with independently configured collection operations.
/// </summary>
/// <param name="Name">The name of the schedule.</param>
/// <param name="Hours">The hours at which the event starts.</param>
/// <param name="Attendees">The people attending the event.</param>
/// <param name="Notes">Optional notes for attendees.</param>
[Fluentify]
internal sealed partial record Schedule(
    string Name,
    [Descriptor(Clear = "ClearHours", Replace = "ReplaceHours")] ImmutableArray<int> Hours,
    [Descriptor(Replace = "ReplaceAttendees")] List<string> Attendees,
    [Descriptor(Clear = "ClearNotes")] IReadOnlyList<string>? Notes = default);