namespace Fluentify.Console.Class.RequestTests;

public sealed class WhenHeadersAreUpdated
{
    private const string Accept = "Accept";
    private const string Json = "application/json";

    [Test]
    public void GivenAnEquivalentKeyThenTheNewValueReplacesOnlyTheMatchingHeaderOnTheCopy()
    {
        // Arrange
        const string Original = "text/plain";
        const string Language = "Accept-Language";
        var request = new Request { Path = "/orders" };
        request.Headers.Add(Accept, Original);
        request.Headers.Add(Language, "en");

        // Act
        Request updated = request.WithHeader("accept", Json);

        // Assert
        updated.ShouldNotBeSameAs(request);
        updated.Path.ShouldBe(request.Path);
        updated.Headers.ShouldNotBeSameAs(request.Headers);
        updated.Headers.Comparer.ShouldBeSameAs(request.Headers.Comparer);
        updated.Headers.Count.ShouldBe(2);
        updated.Headers[Accept].ShouldBe(Json);
        updated.Headers[Language].ShouldBe(request.Headers[Language]);
        request.Headers[Accept].ShouldBe(Original);
    }

    [Test]
    public void GivenANewHeaderThenRemovalByAnEquivalentKeyPreservesTheIntermediateRequest()
    {
        // Arrange
        var original = new Request();
        Request updated = original.WithHeader(Accept, Json);

        // Act
        Request removed = updated.WithoutHeader("ACCEPT");

        // Assert
        original.Headers.ShouldBeEmpty();
        updated.Headers[Accept].ShouldBe(Json);
        removed.Headers.ShouldBeEmpty();
        removed.Headers.Comparer.ShouldBeSameAs(updated.Headers.Comparer);
    }

    [Test]
    public void GivenAMissingKeyThenRemovalStillCreatesAnIndependentCopy()
    {
        // Arrange
        var request = new Request();
        request.Headers.Add(Accept, Json);

        // Act
        Request updated = request.WithoutHeader("Authorization");

        // Assert
        updated.Headers[Accept].ShouldBe(Json);
        updated.Headers.Clear();
        request.Headers[Accept].ShouldBe(Json);
    }

    [Test]
    public void GivenBulkUpdatesThenAppendReplaceAndClearKeepTheComparer()
    {
        // Arrange
        var request = new Request();
        request.Headers.Add("Authorization", "Bearer");
        var entry = new KeyValuePair<string, string>(Accept, Json);

        // Act
        Request appended = request.WithHeaders(entry);
        Request replaced = appended.ReplaceHeaders(entry);
        Request cleared = replaced.ClearHeaders();

        // Assert
        request.Headers.Count.ShouldBe(1);
        appended.Headers.Count.ShouldBe(2);
        replaced.Headers.Count.ShouldBe(1);
        replaced.Headers["accept"].ShouldBe(Json);
        cleared.Headers.ShouldBeEmpty();
        cleared.Headers.Comparer.ShouldBeSameAs(request.Headers.Comparer);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void GivenANullKeyOrValueThenBothBulkOperationsRejectTheInvalidEntry(bool nullKey)
    {
        // Arrange
        var request = new Request();
        KeyValuePair<string, string> invalid = nullKey
            ? new KeyValuePair<string, string>(default!, Json)
            : new KeyValuePair<string, string>(Accept, default!);
        KeyValuePair<string, string>[] values = [new("Language", "en"), invalid];

        // Act
        Func<Request> append = () => request.WithHeaders(values);
        Func<Request> replace = () => request.ReplaceHeaders(values);

        // Assert
        append
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(values));
        replace
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(values));
        request.Headers.ShouldBeEmpty();
    }

    [Test]
    public void GivenANullArrayThenBothBulkOperationsIdentifyTheValues()
    {
        // Arrange
        var request = new Request();
        KeyValuePair<string, string>[]? values = default;

        // Act
        Func<Request> append = () => request.WithHeaders(values!);
        Func<Request> replace = () => request.ReplaceHeaders(values!);

        // Assert
        append
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(values));
        replace
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(values));
    }

    [Test]
    public void GivenANullKeyThenBothOperationsIdentifyTheKey()
    {
        // Arrange
        string? key = default;
        var request = new Request();

        // Act
        Func<Request> set = () => request.WithHeader(key!, Json);
        Func<Request> remove = () => request.WithoutHeader(key!);

        // Assert
        set
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(key));
        remove
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(key));
    }

    [Test]
    public void GivenANullSubjectThenBothOperationsIdentifyTheSubject()
    {
        // Arrange
        Request? subject = default;

        // Act
        Func<Request> set = () => subject!.WithHeader(Accept, Json);
        Func<Request> remove = () => subject!.WithoutHeader(Accept);

        // Assert
        set
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
        remove
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }

    [Test]
    public void GivenANullHeaderValueThenTheGuardIdentifiesTheValue()
    {
        // Arrange
        string? value = default;
        var request = new Request();

        // Act
        Func<Request> act = () => request.WithHeader(Accept, value!);

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(value));
    }
}