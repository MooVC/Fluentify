namespace Fluentify.Console.Class.PlaylistTests;

public sealed class WhenTracksAreUpdated
{
    [Test]
    public void GivenACustomDescriptorThenAppendReplaceAndClearEachReturnACopy()
    {
        // Arrange
        var original = new Playlist { Name = "Morning", Tracks = [1] };

        // Act
        Playlist appended = original.Including(2);
        Playlist replaced = appended.ReplaceTracks(4, 3, 4);
        Playlist cleared = replaced.ClearTracks();
        Playlist restarted = cleared.Including(5);

        // Assert
        original.Tracks.ShouldBe(new[] { 1 });
        appended.Tracks.ShouldBe(new[] { 1, 2 });
        replaced.ShouldNotBeSameAs(appended);
        replaced.Name.ShouldBe(original.Name);
        replaced.Tracks.ShouldBe(new[] { 4, 3, 4 });
        cleared.ShouldNotBeSameAs(replaced);
        cleared.Name.ShouldBe(original.Name);
        cleared.Tracks.ShouldBeEmpty();
        restarted.Tracks.ShouldBe(new[] { 5 });
    }

    [Test]
    public void GivenAnArrayThenReplacementTakesACopyOfTheArguments()
    {
        // Arrange
        var original = new Playlist();
        int[] values = [1, 2];

        // Act
        Playlist replaced = original.ReplaceTracks(values);
        values[0] = 3;

        // Assert
        replaced.Tracks.ShouldBe(new[] { 1, 2 });
    }

    [Test]
    public void GivenNoReplacementValuesThenTheCopyHasNoTracks()
    {
        // Arrange
        var original = new Playlist { Tracks = [1] };

        // Act
        Playlist replaced = original.ReplaceTracks();

        // Assert
        original.Tracks.ShouldBe(new[] { 1 });
        replaced.Tracks.ShouldBeEmpty();
    }

    [Test]
    public void GivenANullSubjectWhenClearingThenTheGuardIdentifiesTheSubject()
    {
        // Arrange
        Playlist? subject = default;

        // Act
        Func<Playlist> act = () => subject!.ClearTracks();

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }

    [Test]
    [Arguments("subject")]
    [Arguments("values")]
    public void GivenAMissingArgumentWhenReplacingThenTheGuardIdentifiesTheArgument(string missing)
    {
        // Arrange
        Playlist subject = missing == nameof(subject) ? default! : new Playlist();
        int[] values = missing == nameof(values) ? default! : [1];

        // Act
        Func<Playlist> act = () => subject.ReplaceTracks(values);

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(missing);
    }
}