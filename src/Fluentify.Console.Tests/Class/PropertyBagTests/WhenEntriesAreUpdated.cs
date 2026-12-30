namespace Fluentify.Console.Class.PropertyBagTests;

public sealed class WhenEntriesAreUpdated
{
    [Test]
    public void GivenANullableValueTypeThenAllUpdatesAcceptMissingValues()
    {
        // Arrange
        var original = new PropertyBag<int?, string>();
        var entry = new KeyValuePair<string, int?>("Count", default);

        // Act
        PropertyBag<int?, string> appended = original.WithValues(entry);
        PropertyBag<int?, string> replaced = original.ReplaceValues(entry);
        PropertyBag<int?, string> updated = original.WithValue(entry.Key, default);

        // Assert
        appended.Values[entry.Key].ShouldBeNull();
        replaced.Values[entry.Key].ShouldBeNull();
        updated.Values[entry.Key].ShouldBeNull();
        original.Values.ShouldBeEmpty();
    }

    [Test]
    public void GivenANullableReferenceTypeThenAllUpdatesAcceptMissingValues()
    {
        // Arrange
        var original = new PropertyBag<string?, string>();
        var entry = new KeyValuePair<string, string?>("Name", default);

        // Act
        PropertyBag<string?, string> appended = original.WithValues(entry);
        PropertyBag<string?, string> replaced = original.ReplaceValues(entry);
        PropertyBag<string?, string> updated = original.WithValue(entry.Key, default);

        // Assert
        appended.Values[entry.Key].ShouldBeNull();
        replaced.Values[entry.Key].ShouldBeNull();
        updated.Values[entry.Key].ShouldBeNull();
        original.Values.ShouldBeEmpty();
    }

    [Test]
    public void GivenADynamicKeyThenImmutableUpdatesCanReplaceAnExistingValueWithNull()
    {
        // Arrange
        var original = new PropertyBag<int?, string>();
        var entry = new KeyValuePair<dynamic, int?>("Count", default);
        PropertyBag<int?, string> populated = original.WithProperty("Count", 1);

        // Act
        PropertyBag<int?, string> updated = populated.WithProperty("Count", default);
        PropertyBag<int?, string> replaced = populated.ReplaceProperties(entry);

        // Assert
        updated.Properties["Count"].ShouldBeNull();
        replaced.Properties["Count"].ShouldBeNull();
        populated.Properties["Count"].ShouldBe(1);
    }

    [Test]
    public void GivenANotNullConstraintThenAllUpdatesRejectMissingValues()
    {
        // Arrange
        var original = new PropertyBag<int?, string>();
        var entry = new KeyValuePair<string, string>("Name", default!);

        // Act
        Func<PropertyBag<int?, string>> append = () => original.WithRequiredValues(entry);
        Func<PropertyBag<int?, string>> replace = () => original.ReplaceRequiredValues(entry);
        Func<PropertyBag<int?, string>> set = () => original.WithRequiredValue(entry.Key, entry.Value);

        // Assert
        append
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe("values");
        replace
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe("values");
        set
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe("value");
    }

    [Test]
    [Arguments(true, "key")]
    [Arguments(false, "value")]
    public void GivenANullDynamicArgumentThenAllUpdatesIdentifyTheInvalidParameter(bool nullKey, string parameter)
    {
        // Arrange
        var original = new PropertyBag<int?, string>();
        object key = nullKey ? default! : "Count";
        object value = nullKey ? "One" : default!;
        var entry = new KeyValuePair<dynamic, dynamic>(key, value);

        // Act
        Func<PropertyBag<int?, string>> append = () => original.WithAttributes(entry);
        Func<PropertyBag<int?, string>> replace = () => original.ReplaceAttributes(entry);
        Func<PropertyBag<int?, string>> set = () => original.WithAttribute(key, value);

        // Assert
        append
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe("values");
        replace
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe("values");
        set
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(parameter);
    }
}