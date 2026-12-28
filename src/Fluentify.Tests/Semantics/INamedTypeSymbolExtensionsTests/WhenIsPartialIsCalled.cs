namespace Fluentify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenIsPartialIsCalled
{
    [Test]
    public void GivenNullSymbolThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => INamedTypeSymbolExtensions.IsPartial(null!, new());

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("symbol");
        exception.Message.ShouldStartWith(INamedTypeSymbolExtensions_IsPartial_Resources.IsPartialSymbolRequired);
    }

    [Test]
    public void GivenNullNestingThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => INamedTypeSymbolExtensions.IsPartial(Substitute.For<INamedTypeSymbol>(), null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("nesting");
        exception.Message.ShouldStartWith(INamedTypeSymbolExtensions_IsPartial_Resources.IsPartialNestingRequired);
    }
}