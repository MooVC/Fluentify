namespace Fluentify.Semantics.ITypeSymbolExtensionsTests;

public sealed class WhenIsNonNullableValueTypeIsCalled
{
    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.IsNonNullableValueType(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(ITypeSymbolExtensions_IsNonNullableValueType_Resources.IsNonNullableValueTypeTypeRequired);
    }
}