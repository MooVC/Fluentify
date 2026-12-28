namespace Fluentify.Semantics.PropertyNameEqualityComparerTests;

public sealed class WhenGetHashCodeIsCalled
{
    [Test]
    public void GivenNullPropertyThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => PropertyNameEqualityComparer.Instance.GetHashCode(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("property");
        exception.Message.ShouldStartWith(PropertyNameEqualityComparer_Resources.GetHashCodePropertyRequired);
    }
}