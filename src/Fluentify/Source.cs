namespace Fluentify
{
    using Light.GuardClauses;
    using MooVC.Syntax;
    using static Fluentify.Source_Resources;

    internal readonly struct Source
    {
        internal Source(Snippet content, string hint)
        {
            Content = content.MustNotBeNull(message: SourceContentRequired);
            Hint = hint.MustNotBeNullOrWhiteSpace(message: SourceHintRequired);
        }

        public Snippet Content { get; }

        public string Hint { get; }
    }
}