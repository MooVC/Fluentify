namespace Fluentify.Console.Class.RequestTests;

using System.Collections.Immutable;

public sealed class WhenParametersAreUpdated
{
    [Test]
    public void GivenEquivalentValuesThenTheSuppliedValueAndOriginalKeyAreRetained()
    {
        // Arrange
        const string Key = "Query";
        const string Original = "Text";
        const string Replacement = "TEXT";
        ImmutableDictionary<string, string> parameters = ImmutableDictionary
            .Create<string, string>(StringComparer.OrdinalIgnoreCase, StringComparer.OrdinalIgnoreCase)
            .Add(Key, Original);
        var request = new Request { Parameters = parameters };

        // Act
        Request updated = request.WithParameter("query", Replacement);

        // Assert
        updated.Parameters.Keys
            .ShouldHaveSingleItem()
            .ShouldBeSameAs(Key);
        updated.Parameters[Key].ShouldBeSameAs(Replacement);
        updated.Parameters.KeyComparer.ShouldBeSameAs(parameters.KeyComparer);
        updated.Parameters.ValueComparer.ShouldBeSameAs(parameters.ValueComparer);
        parameters[Key].ShouldBe(Original);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void GivenANullKeyOrValueThenReplacementRejectsTheInvalidEntry(bool nullKey)
    {
        // Arrange
        var request = new Request();
        KeyValuePair<string, string> invalid = nullKey
            ? new KeyValuePair<string, string>(default!, "Text")
            : new KeyValuePair<string, string>("Query", default!);
        KeyValuePair<string, string>[] values = [new("Page", "1"), invalid];

        // Act
        Func<Request> replace = () => request.ReplaceParameters(values);

        // Assert
        replace
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(values));
        request.Parameters.ShouldBeEmpty();
    }
}