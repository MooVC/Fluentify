namespace Fluentify.Semantics.ITypeSymbolExtensionsTests;

using static Fluentify.Semantics.ITypeSymbolExtensions_Resources;

public sealed class WhenIsNonNullableValueTypeIsCalled
{
    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.IsNonNullableValueType(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(IsNonNullableValueTypeTypeRequired);
    }
}