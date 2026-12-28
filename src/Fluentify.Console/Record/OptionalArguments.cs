namespace Fluentify.Console.Record;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// A positional record with only optional arguments.
/// </summary>
[Fluentify]
[SuppressMessage("Major Code Smell", "S3427", Justification = "The generated parameterless constructor must satisfy new() and preserve all optional arguments.")]
internal sealed partial record OptionalArguments(int RetryCount = 3, string Message = "Retry \"now\"\n", DayOfWeek Day = DayOfWeek.Monday);