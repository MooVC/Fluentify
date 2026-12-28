namespace Fluentify;

using Light.GuardClauses;
using MooVC.Syntax;

internal readonly struct Source(Snippet content, string hint)
{
    public Snippet Content { get; } = content.MustNotBeNull(message: Source_Resources.SourceContentRequired);

    public string Hint { get; } = hint.MustNotBeNullOrWhiteSpace(message: Source_Resources.SourceHintRequired);
}