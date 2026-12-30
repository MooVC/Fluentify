namespace Fluentify.Console.Record.DocumentTests;

using System.Collections.Immutable;

public sealed class WhenMetadataIsUpdated
{
    private const string Author = "Author";
    private const string Name = "Report";

    [Test]
    public void GivenCustomComparersThenSettingAndRemovingEntriesPreserveBothComparers()
    {
        // Arrange
        const string Original = "Sam";
        const string Replacement = "Alex";
        ImmutableSortedDictionary<string, string?> metadata = ImmutableSortedDictionary
            .Create<string, string?>(StringComparer.OrdinalIgnoreCase, StringComparer.OrdinalIgnoreCase)
            .Add(Author, Original);
        var document = new Document(Name, metadata);

        // Act
        Document updated = document.WithEntry("author", Replacement);
        Document removed = updated.WithoutEntry("AUTHOR");

        // Assert
        document.Metadata.ShouldBeSameAs(metadata);
        metadata[Author].ShouldBe(Original);
        updated.ShouldNotBeSameAs(document);
        updated.Name.ShouldBe(Name);
        ImmutableSortedDictionary<string, string?> updatedMetadata = updated.Metadata.ShouldNotBeNull();
        updatedMetadata.Count.ShouldBe(1);
        updatedMetadata[Author].ShouldBe(Replacement);
        updatedMetadata.KeyComparer.ShouldBeSameAs(metadata.KeyComparer);
        updatedMetadata.ValueComparer.ShouldBeSameAs(metadata.ValueComparer);
        ImmutableSortedDictionary<string, string?> removedMetadata = removed.Metadata.ShouldNotBeNull();
        removedMetadata.ShouldBeEmpty();
        removedMetadata.KeyComparer.ShouldBeSameAs(metadata.KeyComparer);
        removedMetadata.ValueComparer.ShouldBeSameAs(metadata.ValueComparer);
    }

    [Test]
    public void GivenEquivalentValuesThenTheSuppliedValueAndOriginalKeyAreRetained()
    {
        // Arrange
        const string Original = "Sam";
        const string Replacement = "SAM";
        ImmutableSortedDictionary<string, string?> metadata = ImmutableSortedDictionary
            .Create<string, string?>(StringComparer.OrdinalIgnoreCase, StringComparer.OrdinalIgnoreCase)
            .Add(Author, Original);
        var document = new Document(Name, metadata);

        // Act
        Document updated = document.WithEntry("author", Replacement);

        // Assert
        ImmutableSortedDictionary<string, string?> result = updated.Metadata.ShouldNotBeNull();
        result.Keys
            .ShouldHaveSingleItem()
            .ShouldBeSameAs(Author);
        result[Author].ShouldBeSameAs(Replacement);
        result.KeyComparer.ShouldBeSameAs(metadata.KeyComparer);
        result.ValueComparer.ShouldBeSameAs(metadata.ValueComparer);
        metadata[Author].ShouldBe(Original);
    }

    [Test]
    public void GivenBulkUpdatesThenBothComparersAreRetained()
    {
        // Arrange
        ImmutableSortedDictionary<string, string?> metadata = ImmutableSortedDictionary
            .Create<string, string?>(StringComparer.OrdinalIgnoreCase, StringComparer.OrdinalIgnoreCase)
            .Add("Title", Name);
        var original = new Document(Name, metadata);
        var entry = new KeyValuePair<string, string?>(Author, default);

        // Act
        Document replaced = original.ReplaceMetadata(entry);
        Document cleared = replaced.ClearMetadata();

        // Assert
        original.Metadata.ShouldBeSameAs(metadata);
        ImmutableSortedDictionary<string, string?> replacement = replaced.Metadata.ShouldNotBeNull();
        replacement.Count.ShouldBe(1);
        replacement["author"].ShouldBeNull();
        ImmutableSortedDictionary<string, string?> empty = cleared.Metadata.ShouldNotBeNull();
        empty.ShouldBeEmpty();
        empty.KeyComparer.ShouldBeSameAs(metadata.KeyComparer);
        empty.ValueComparer.ShouldBeSameAs(metadata.ValueComparer);
    }

    [Test]
    public void GivenNoMetadataThenAnEntryCanBeAddedWithANullValue()
    {
        // Arrange
        var original = new Document(Name);

        // Act
        Document updated = original.WithEntry(Author, default);

        // Assert
        original.Metadata.ShouldBeNull();
        ImmutableSortedDictionary<string, string?> metadata = updated.Metadata.ShouldNotBeNull();
        metadata[Author].ShouldBeNull();
    }

    [Test]
    public void GivenNoMetadataThenRemovalCreatesAnEmptyDictionaryOnTheCopy()
    {
        // Arrange
        var original = new Document(Name);

        // Act
        Document updated = original.WithoutEntry(Author);

        // Assert
        original.Metadata.ShouldBeNull();
        updated.Metadata
            .ShouldNotBeNull()
            .ShouldBeEmpty();
    }
}