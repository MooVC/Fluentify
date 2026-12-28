namespace Fluentify;

using Light.GuardClauses;
using MooVC.Syntax;
using static Fluentify.Source_Resources;

internal readonly struct Source(Snippet content, string hint)
{
    public Snippet Content { get; } = content.MustNotBeNull(message: SourceContentRequired);

    public string Hint { get; } = hint.MustNotBeNullOrWhiteSpace(message: SourceHintRequired);
}