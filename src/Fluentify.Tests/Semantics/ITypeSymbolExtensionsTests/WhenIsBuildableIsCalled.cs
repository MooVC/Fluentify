namespace Fluentify.Semantics.ITypeSymbolExtensionsTests;

using Fluentify.Semantics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class WhenIsBuildableIsCalled
{
    public static IEnumerable<(Compilation Compilation, string Property, Definition Definition)> GivenABuildablePropertyThenTrueIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, "Simple", Classes.Instance.CrossReferenced),
            (Classes.Instance.Compilation, "Name", Classes.Instance.MultipleGenerics),
            (Records.Instance.Compilation, "Simple", Records.Instance.CrossReferenced),
            (Records.Instance.Compilation, "Name", Records.Instance.MultipleGenerics),
        ];
    }

    public static IEnumerable<(Compilation Compilation, string Property, Definition Definition)> GivenANonBuildablePropertyThenFalseIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, "Age", Classes.Instance.Boolean),
            (Classes.Instance.Compilation, "IsRetired", Classes.Instance.Boolean),
            (Classes.Instance.Compilation, "Name", Classes.Instance.Boolean),
            (Classes.Instance.Compilation, "Age", Classes.Instance.MultipleGenerics),
            (Classes.Instance.Compilation, "Attributes", Classes.Instance.MultipleGenerics),
            (Classes.Instance.Compilation, "Age", Classes.Instance.Simple),
            (Classes.Instance.Compilation, "Attributes", Classes.Instance.Simple),
            (Classes.Instance.Compilation, "Name", Classes.Instance.Simple),
            (Classes.Instance.Compilation, "Age", Classes.Instance.SingleGeneric),
            (Classes.Instance.Compilation, "Attributes", Classes.Instance.SingleGeneric),
            (Classes.Instance.Compilation, "Name", Classes.Instance.SingleGeneric),
            (Records.Instance.Compilation, "Age", Records.Instance.Boolean),
            (Records.Instance.Compilation, "IsRetired", Records.Instance.Boolean),
            (Records.Instance.Compilation, "Name", Records.Instance.Boolean),
            (Records.Instance.Compilation, "Age", Records.Instance.MultipleGenerics),
            (Records.Instance.Compilation, "Attributes", Records.Instance.MultipleGenerics),
            (Records.Instance.Compilation, "Age", Records.Instance.Simple),
            (Records.Instance.Compilation, "Attributes", Records.Instance.Simple),
            (Records.Instance.Compilation, "Name", Records.Instance.Simple),
            (Records.Instance.Compilation, "Age", Records.Instance.SingleGeneric),
            (Records.Instance.Compilation, "Attributes", Records.Instance.SingleGeneric),
            (Records.Instance.Compilation, "Name", Records.Instance.SingleGeneric),
        ];
    }

    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.IsBuildable(null!, CSharpCompilation.Create("Example"), CancellationToken.None);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(ITypeSymbolExtensions_IsBuildable_Resources.IsBuildableTypeRequired);
    }

    [Test]
    public void GivenNullCompilationThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.IsBuildable(Substitute.For<ITypeSymbol>(), null!, CancellationToken.None);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("compilation");
        exception.Message.ShouldStartWith(ITypeSymbolExtensions_IsBuildable_Resources.IsBuildableCompilationRequired);
    }

    [Test]
    [MethodDataSource(nameof(GivenABuildablePropertyThenTrueIsReturnedData))]
    public void GivenABuildablePropertyThenTrueIsReturned(Compilation compilation, string property, Definition definition)
    {
        // Arrange
        IPropertySymbol symbol = definition.GetProperty(property);

        // Act
        bool isBuildable = symbol.Type.IsBuildable(compilation, CancellationToken.None);

        // Assert
        isBuildable.ShouldBeTrue();
    }

    [Test]
    [MethodDataSource(nameof(GivenANonBuildablePropertyThenFalseIsReturnedData))]
    public void GivenANonBuildablePropertyThenFalseIsReturned(Compilation compilation, string property, Definition definition)
    {
        // Arrange
        IPropertySymbol symbol = definition.GetProperty(property);

        // Act
        bool isBuildable = symbol.Type.IsBuildable(compilation, CancellationToken.None);

        // Assert
        isBuildable.ShouldBeFalse();
    }
}