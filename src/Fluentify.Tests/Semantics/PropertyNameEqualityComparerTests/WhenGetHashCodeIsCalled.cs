namespace Fluentify.Semantics.PropertyNameEqualityComparerTests;

using static Fluentify.Semantics.PropertyNameEqualityComparer_Resources;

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
        exception.Message.ShouldStartWith(GetHashCodePropertyRequired);
    }
}