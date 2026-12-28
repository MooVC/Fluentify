namespace Fluentify.Semantics.PropertyNameEqualityComparerTests;

using Microsoft.CodeAnalysis;

public sealed class WhenEqualsIsCalled
{
    [Test]
    public void GivenTwoNullPropertiesThenTrueIsReturned()
    {
        // Arrange & Act
        bool result = PropertyNameEqualityComparer.Instance.Equals(null, null);

        // Assert
        result.ShouldBeTrue();
    }

    [Test]
    public void GivenOneNullPropertyThenFalseIsReturnedInEitherOrder()
    {
        // Arrange
        IPropertySymbol property = Substitute.For<IPropertySymbol>();
        PropertyNameEqualityComparer comparer = PropertyNameEqualityComparer.Instance;

        // Act
        bool left = comparer.Equals(null, property);
        bool right = comparer.Equals(property, null);

        // Assert
        left.ShouldBeFalse();
        right.ShouldBeFalse();
    }
}