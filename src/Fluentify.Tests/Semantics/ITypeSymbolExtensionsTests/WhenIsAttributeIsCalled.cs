namespace Fluentify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenIsAttributeIsCalled
{
    [Test]
    public void GivenNullSymbolThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.IsAttribute(null!, "Example");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("symbol");
        exception.Message.ShouldStartWith(ITypeSymbolExtensions_IsAttribute_Resources.IsAttributeSymbolRequired);
    }

    [Test]
    public void GivenNullNameThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.IsAttribute(Substitute.For<ITypeSymbol>(), null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(ITypeSymbolExtensions_IsAttribute_Resources.IsAttributeNameRequired);
    }

    [Test]
    [Arguments("")]
    [Arguments("  ")]
    public void GivenBlankNameThenArgumentExceptionIsThrown(string name)
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.IsAttribute(Substitute.For<ITypeSymbol>(), name);

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(ITypeSymbolExtensions_IsAttribute_Resources.IsAttributeNameRequired);
    }

    [Test]
    public void GivenAMatchingSymbolThenTrueIsReturned()
    {
        // Arrange
        ITypeSymbol attribute = Substitute.For<ITypeSymbol>();
        _ = attribute.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Returns("Fluentify.TestAttribute");

        // Act
        bool result = attribute.IsAttribute("Test");

        // Assert
        result.ShouldBeTrue();
    }

    [Test]
    public void GivenANonMatchingSymbolThenFalseIsReturned()
    {
        // Arrange
        ITypeSymbol attribute = Substitute.For<ITypeSymbol>();
        _ = attribute.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Returns("Fluentify.OtherAttribute");

        // Act
        bool result = attribute.IsAttribute("Test");

        // Assert
        result.ShouldBeFalse();
    }

    [Test]
    public void GivenASymbolWithAMatchingNameWhenTheNamespaceIsDifferentThenFalseIsReturned()
    {
        // Arrange
        ITypeSymbol attribute = Substitute.For<ITypeSymbol>();
        _ = attribute.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Returns("Fluentify.Tests.TestAttribute");

        // Act
        bool result = attribute.IsAttribute("Test");

        // Assert
        result.ShouldBeFalse();
    }
}