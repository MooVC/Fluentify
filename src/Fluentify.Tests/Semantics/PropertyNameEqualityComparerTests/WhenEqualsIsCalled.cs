namespace Fluentify.Semantics.PropertyNameEqualityComparerTests;

using Microsoft.CodeAnalysis;

public sealed class WhenEqualsIsCalled
{
    [Test]
    public void GivenTwoNullPropertiesThenTrueIsReturned()
    {
        // Arrange & Act
        bool result = PropertyNameEqualityComparer.Instance.Equals(default, default);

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
        bool left = comparer.Equals(default, property);
        bool right = comparer.Equals(property, default);

        // Assert
        left.ShouldBeFalse();
        right.ShouldBeFalse();
    }
}