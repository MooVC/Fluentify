namespace Fluentify.Syntax.StringExtensionsTests;

using static Fluentify.Syntax.StringExtensions_Resources;

public sealed class WhenToTypeSymbolIsCalled
{
    [Test]
    [Arguments("CustomerAttribute")]
    [Arguments("global::CustomerAttribute")]
    [Arguments("global::Demo.CustomerAttribute")]
    [Arguments("(int, global::Demo.CustomerAttribute)")]
    public void GivenATypeSpellingThenTheExactSpellingIsPreserved(string spelling)
    {
        // Arrange & Act
        string result = spelling
            .ToTypeSymbol()
            .ToSnippet(Configuration.Options);

        // Assert
        result.ShouldBe(spelling);
    }

    [Test]
    public void GivenNullSpellingThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => StringExtensions.ToTypeSymbol(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("spelling");
        exception.Message.ShouldStartWith(ToTypeSymbolSpellingRequired);
    }
}