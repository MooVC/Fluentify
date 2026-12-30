namespace Fluentify.Console.Class.PlaylistTests;

public sealed class WhenTagsAreUpdated
{
    [Test]
    public void GivenACaseInsensitiveSetThenReplacingAndClearingPreserveTheComparer()
    {
        // Arrange
        const string Original = "Acoustic";
        var playlist = new Playlist();
        Playlist original = playlist.WithTags(Original);

        // Act
        Playlist replaced = original.ReplaceTags("Jazz", "JAZZ");
        Playlist cleared = replaced.ClearTags();

        // Assert
        original.Tags.ShouldContain(Original);
        replaced.Tags.Count.ShouldBe(1);
        replaced.Tags.KeyComparer.ShouldBeSameAs(original.Tags.KeyComparer);
        replaced.Tags
            .Contains("jazz")
            .ShouldBeTrue();
        cleared.Tags.IsEmpty.ShouldBeTrue();
        cleared.Tags.KeyComparer.ShouldBeSameAs(original.Tags.KeyComparer);
    }
}