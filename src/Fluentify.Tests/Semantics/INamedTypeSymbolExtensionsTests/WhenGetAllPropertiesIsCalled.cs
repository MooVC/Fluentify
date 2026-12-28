namespace Fluentify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class WhenGetAllPropertiesIsCalled
{
    [Test]
    public void GivenNullSymbolThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => INamedTypeSymbolExtensions.GetAllProperties(null!, CSharpCompilation.Create("Example"), CancellationToken.None);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("symbol");
        exception.Message.ShouldStartWith(INamedTypeSymbolExtensions_GetAllProperties_Resources.GetAllPropertiesSymbolRequired);
    }

    [Test]
    public void GivenNullCompilationThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => INamedTypeSymbolExtensions.GetAllProperties(Substitute.For<INamedTypeSymbol>(), null!, CancellationToken.None);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("compilation");
        exception.Message.ShouldStartWith(INamedTypeSymbolExtensions_GetAllProperties_Resources.GetAllPropertiesCompilationRequired);
    }
}