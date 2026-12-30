namespace Fluentify.Console.DescriptorAttributeTests;

public sealed class WhenDescriptorAttributeIsConstructed
{
    [Test]
    public void GivenCollectionMethodNamesThenTheAppendNameIsPreserved()
    {
        // Arrange
        const string Append = "Including";
        const string Clear = "ClearLines";
        const string Replace = "ReplaceLines";

        // Act
        var actual = new DescriptorAttribute(Append) { Clear = Clear, Replace = Replace };

        // Assert
        actual.Value.ShouldBe(Append);
        actual.Clear.ShouldBe(Clear);
        actual.Replace.ShouldBe(Replace);
    }

    [Test]
    public void GivenNoArgumentsThenNeitherCollectionMethodIsRequested()
    {
        // Arrange & Act
        var actual = new DescriptorAttribute();

        // Assert
        actual.Value.ShouldBeEmpty();
        actual.Clear.ShouldBeNull();
        actual.Replace.ShouldBeNull();
    }

    [Test]
    public void GivenNullValueThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Func<DescriptorAttribute> act = () => new DescriptorAttribute(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("value");
        exception.Message.ShouldStartWith("The attribute argument must not be null.");
    }
}