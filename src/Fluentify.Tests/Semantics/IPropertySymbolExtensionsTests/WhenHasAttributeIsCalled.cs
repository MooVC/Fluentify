namespace Fluentify.Semantics.IPropertySymbolExtensionsTests;

using Microsoft.CodeAnalysis;
using static Fluentify.Semantics.IPropertySymbolExtensions_Resources;

public sealed class WhenHasAttributeIsCalled
{
    [Test]
    public void GivenNullPropertyThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => IPropertySymbolExtensions.HasAttribute(default!, "Example");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("property");
        exception.Message.ShouldStartWith(HasAttributePropertyRequired);
    }

    [Test]
    public void GivenNullNameThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => IPropertySymbolExtensions.HasAttribute(Substitute.For<IPropertySymbol>(), default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(HasAttributeNameRequired);
    }

    [Test]
    [Arguments("")]
    [Arguments("  ")]
    public void GivenBlankNameThenArgumentExceptionIsThrown(string name)
    {
        // Arrange & Act
        Action act = () => IPropertySymbolExtensions.HasAttribute(Substitute.For<IPropertySymbol>(), name);

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(HasAttributeNameRequired);
    }

    [Test]
    public void GivenPropertyParameterWithMatchingAttributeThenReturnsTrue()
    {
        // Arrange
        INamedTypeSymbol @class = Substitute.For<INamedTypeSymbol>();
        _ = @class
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            .Returns("Fluentify.TestAttribute");

        AttributeData data = Substitute.For<AttributeData>();
        _ = data.AttributeClass.Returns(@class);

        IParameterSymbol parameter = Substitute.For<IParameterSymbol>();
        _ = parameter
            .GetAttributes()
            .Returns([data]);

        IPropertySymbol property = Substitute.For<IPropertySymbol>();
        _ = property
            .GetAttributes()
            .Returns([]);
        _ = property.Name.Returns("Property");

        INamedTypeSymbol containingType = Substitute.For<INamedTypeSymbol>();
        _ = containingType.IsRecord.Returns(true);
        _ = containingType.InstanceConstructors.Returns([Substitute.For<IMethodSymbol>()]);
        _ = containingType.InstanceConstructors[0].Parameters.Returns([parameter]);
        _ = property.ContainingType.Returns(containingType);
        _ = parameter.Name.Returns("Property");

        // Act
        bool result = property.HasAttribute("Test");

        // Assert
        result.ShouldBeTrue();
    }

    [Test]
    public void GivenPropertyParameterWithNoAttributesThenReturnsFalse()
    {
        // Arrange
        IParameterSymbol parameter = Substitute.For<IParameterSymbol>();
        _ = parameter
            .GetAttributes()
            .Returns([]);

        IPropertySymbol property = Substitute.For<IPropertySymbol>();
        _ = property
            .GetAttributes()
            .Returns([]);
        _ = property.Name.Returns("Property");

        INamedTypeSymbol containingType = Substitute.For<INamedTypeSymbol>();
        _ = containingType.IsRecord.Returns(true);
        _ = containingType.InstanceConstructors.Returns([Substitute.For<IMethodSymbol>()]);
        _ = containingType.InstanceConstructors[0].Parameters.Returns([parameter]);
        _ = property.ContainingType.Returns(containingType);
        _ = parameter.Name.Returns("Property");

        // Act
        bool result = property.HasAttribute("Test");

        // Assert
        result.ShouldBeFalse();
    }

    [Test]
    public void GivenPropertyParameterWithNonMatchingAttributeThenReturnsFalse()
    {
        // Arrange
        INamedTypeSymbol @class = Substitute.For<INamedTypeSymbol>();
        _ = @class
            .ToDisplayString()
            .Returns("Fluentify.OtherAttribute");

        AttributeData data = Substitute.For<AttributeData>();
        _ = data.AttributeClass.Returns(@class);

        IParameterSymbol parameter = Substitute.For<IParameterSymbol>();
        _ = parameter
            .GetAttributes()
            .Returns([data]);

        IPropertySymbol property = Substitute.For<IPropertySymbol>();
        _ = property
            .GetAttributes()
            .Returns([]);
        _ = property.Name.Returns("Property");

        INamedTypeSymbol containingType = Substitute.For<INamedTypeSymbol>();
        _ = containingType.IsRecord.Returns(true);
        _ = containingType.InstanceConstructors.Returns([Substitute.For<IMethodSymbol>()]);
        _ = containingType.InstanceConstructors[0].Parameters.Returns([parameter]);
        _ = property.ContainingType.Returns(containingType);
        _ = parameter.Name.Returns("Property");

        // Act
        bool result = property.HasAttribute("Test");

        // Assert
        result.ShouldBeFalse();
    }

    [Test]
    public void GivenPropertyWithMatchingAttributeThenReturnsTrue()
    {
        // Arrange
        INamedTypeSymbol @class = Substitute.For<INamedTypeSymbol>();
        _ = @class
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            .Returns("Fluentify.TestAttribute");

        AttributeData data = Substitute.For<AttributeData>();
        _ = data.AttributeClass.Returns(@class);

        IPropertySymbol property = Substitute.For<IPropertySymbol>();
        _ = property
            .GetAttributes()
            .Returns([data]);

        // Act
        bool result = property.HasAttribute("Test");

        // Assert
        result.ShouldBeTrue();
    }

    [Test]
    public void GivenPropertyWithNoAttributesThenReturnsFalse()
    {
        // Arrange
        IPropertySymbol property = Substitute.For<IPropertySymbol>();
        _ = property
            .GetAttributes()
            .Returns([]);

        // Act
        bool result = property.HasAttribute("Test");

        // Assert
        result.ShouldBeFalse();
    }

    [Test]
    public void GivenPropertyWithNonMatchingAttributeThenReturnsFalse()
    {
        // Arrange
        INamedTypeSymbol @class = Substitute.For<INamedTypeSymbol>();
        _ = @class
            .ToDisplayString()
            .Returns("Fluentify.OtherAttribute");

        AttributeData data = Substitute.For<AttributeData>();
        _ = data.AttributeClass.Returns(@class);

        IPropertySymbol property = Substitute.For<IPropertySymbol>();
        _ = property
            .GetAttributes()
            .Returns([data]);

        // Act
        bool result = property.HasAttribute("Test");

        // Assert
        result.ShouldBeFalse();
    }

    [Test]
    public void GivenPropertyWithoutParameterThenReturnsFalse()
    {
        // Arrange
        IPropertySymbol property = Substitute.For<IPropertySymbol>();
        _ = property
            .GetAttributes()
            .Returns([]);

        INamedTypeSymbol containingType = Substitute.For<INamedTypeSymbol>();
        _ = containingType.IsRecord.Returns(false);
        _ = property.ContainingType.Returns(containingType);

        // Act
        bool result = property.HasAttribute("Test");

        // Assert
        result.ShouldBeFalse();
    }
}