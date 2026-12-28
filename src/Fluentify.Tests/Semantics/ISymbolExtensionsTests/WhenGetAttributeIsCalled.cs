namespace Fluentify.Semantics.ISymbolExtensionsTests;

using Microsoft.CodeAnalysis;
using static Fluentify.Semantics.ISymbolExtensions_Resources;

public sealed class WhenGetAttributeIsCalled
{
    [Test]
    public void GivenNullSymbolThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => default(ISymbol)!.GetAttribute("Example");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("symbol");
        exception.Message.ShouldStartWith(GetAttributeSymbolRequired);
    }

    [Test]
    public void GivenNullNameThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => Substitute
            .For<ISymbol>()
            .GetAttribute(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(GetAttributeNameRequired);
    }

    [Test]
    [Arguments("")]
    [Arguments("  ")]
    public void GivenBlankNameThenArgumentExceptionIsThrown(string name)
    {
        // Arrange & Act
        Action act = () => Substitute
            .For<ISymbol>()
            .GetAttribute(name);

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(GetAttributeNameRequired);
    }

    [Test]
    public void GivenSymbolWithMatchingAttributeThenReturnsAttributeData()
    {
        // Arrange
        INamedTypeSymbol @class = Substitute.For<INamedTypeSymbol>();
        _ = @class
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            .Returns("Fluentify.TestAttribute");

        AttributeData data = Substitute.For<AttributeData>();
        _ = data.AttributeClass.Returns(@class);

        ISymbol symbol = Substitute.For<ISymbol>();
        _ = symbol
            .GetAttributes()
            .Returns([data]);

        // Act
        AttributeData? result = symbol.GetAttribute("Test");

        // Assert
        result.ShouldBe(data);
    }

    [Test]
    public void GivenSymbolWithNoAttributesThenReturnsNull()
    {
        // Arrange
        ISymbol symbol = Substitute.For<ISymbol>();
        _ = symbol
            .GetAttributes()
            .Returns([]);

        // Act
        AttributeData? result = symbol.GetAttribute("Test");

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void GivenSymbolWithNonMatchingAttributeThenReturnsNull()
    {
        // Arrange
        INamedTypeSymbol @class = Substitute.For<INamedTypeSymbol>();
        _ = @class
            .ToDisplayString()
            .Returns("Fluentify.OtherAttribute");

        AttributeData data = Substitute.For<AttributeData>();
        _ = data.AttributeClass.Returns(@class);

        ISymbol symbol = Substitute.For<ISymbol>();
        _ = symbol
            .GetAttributes()
            .Returns([data]);

        // Act
        AttributeData? result = symbol.GetAttribute("Test");

        // Assert
        result.ShouldBeNull();
    }
}