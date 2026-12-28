namespace Fluentify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using static Fluentify.Semantics.INamedTypeSymbolExtensions_Resources;

public sealed class WhenGetAllPropertiesIsCalled
{
    [Test]
    public void GivenNullSymbolThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => INamedTypeSymbolExtensions.GetAllProperties(default!, CSharpCompilation.Create("Example"), CancellationToken.None);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("symbol");
        exception.Message.ShouldStartWith(GetAllPropertiesSymbolRequired);
    }

    [Test]
    public void GivenNullCompilationThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => INamedTypeSymbolExtensions.GetAllProperties(Substitute.For<INamedTypeSymbol>(), default!, CancellationToken.None);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("compilation");
        exception.Message.ShouldStartWith(GetAllPropertiesCompilationRequired);
    }
}