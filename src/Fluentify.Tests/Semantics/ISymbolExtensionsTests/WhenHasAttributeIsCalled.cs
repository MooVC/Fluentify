namespace Fluentify.Semantics.ISymbolExtensionsTests;

using Microsoft.CodeAnalysis;
using static Fluentify.Semantics.ISymbolExtensions_Resources;

public sealed class WhenHasAttributeIsCalled
{
    [Test]
    public void GivenNullSymbolThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => default(ISymbol)!.HasAttribute("Example");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("symbol");
        exception.Message.ShouldStartWith(HasAttributeSymbolRequired);
    }

    [Test]
    public void GivenNullNameThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => Substitute
            .For<ISymbol>()
            .HasAttribute(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(HasAttributeNameRequired);
    }

    [Test]
    [Arguments("")]
    [Arguments("  ")]
    public void GivenBlankNameThenArgumentExceptionIsThrown(string name)
    {
        // Arrange & Act
        Action act = () => Substitute
            .For<ISymbol>()
            .HasAttribute(name);

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(HasAttributeNameRequired);
    }

    [Test]
    public void GivenSymbolWithMatchingAttributeThenReturnsTrue()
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
        bool result = symbol.HasAttribute("Test");

        // Assert
        result.ShouldBeTrue();
    }

    [Test]
    public void GivenSymbolWithNoAttributesThenReturnsFalse()
    {
        // Arrange
        ISymbol symbol = Substitute.For<ISymbol>();
        _ = symbol
            .GetAttributes()
            .Returns([]);

        // Act
        bool result = symbol.HasAttribute("Test");

        // Assert
        result.ShouldBeFalse();
    }

    [Test]
    public void GivenSymbolWithNonMatchingAttributeThenReturnsFalse()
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
        bool result = symbol.HasAttribute("Test");

        // Assert
        result.ShouldBeFalse();
    }
}