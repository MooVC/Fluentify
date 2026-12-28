namespace Fluentify.Semantics.ITypeSymbolExtensionsTests;

public sealed class WhenIsValueTypeIsCalled
{
    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.IsValueType(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(ITypeSymbolExtensions_IsValueType_Resources.IsValueTypeTypeRequired);
    }
}