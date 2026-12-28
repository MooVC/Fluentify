namespace Fluentify.Semantics.ITypeSymbolExtensionsTests;

public sealed class WhenIsNullableIsCalled
{
    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.IsNullable(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(ITypeSymbolExtensions_IsNullable_Resources.IsNullableTypeRequired);
    }
}