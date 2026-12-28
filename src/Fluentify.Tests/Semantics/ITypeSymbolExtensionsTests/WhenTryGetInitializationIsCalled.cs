namespace Fluentify.Semantics.ITypeSymbolExtensionsTests;

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using static Fluentify.Semantics.ITypeSymbolExtensions_Resources;

public sealed class WhenTryGetInitializationIsCalled
{
    private const string MissingTypeName = "Demo.Missing";

    private const string SkippedTypeName = "Demo.Skipped";

    private const string WithInitializationTypeName = "Demo.WithInitialization";

    private static readonly Compilation _compilation = CreateCompilation();

    [Test]
    public void GivenNullTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => ITypeSymbolExtensions.TryGetInitialization(default!, out _);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("type");
        exception.Message.ShouldStartWith(TryGetInitializationTypeRequired);
    }

    [Test]
    public void GivenTypeWithAutoInitializeWithAttributeThenInitializationIsReturned()
    {
        // Arrange
        INamedTypeSymbol type = _compilation.GetTypeByMetadataName(WithInitializationTypeName)!;

        // Act
        bool result = type.TryGetInitialization(out string initialization);

        // Assert
        result.ShouldBeTrue();
        initialization.ShouldBe("global::Demo.WithInitialization.Create()");
    }

    [Test]
    public void GivenTypeWithMissingMemberThenFalseIsReturned()
    {
        // Arrange
        INamedTypeSymbol type = _compilation.GetTypeByMetadataName(MissingTypeName)!;

        // Act
        bool result = type.TryGetInitialization(out string initialization);

        // Assert
        result.ShouldBeFalse();
        initialization.ShouldBe(string.Empty);
    }

    [Test]
    public void GivenTypeWithSkipAutoInitializationThenFalseIsReturned()
    {
        // Arrange
        INamedTypeSymbol type = _compilation.GetTypeByMetadataName(SkippedTypeName)!;

        // Act
        bool result = type.TryGetInitialization(out string initialization);

        // Assert
        result.ShouldBeFalse();
        initialization.ShouldBe(string.Empty);
    }

    private static Compilation CreateCompilation()
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText("""
            namespace Fluentify
            {
                using System;

                internal sealed class AutoInitializeWithAttribute : Attribute
                {
                    public AutoInitializeWithAttribute(string factory)
                    {
                    }
                }

                internal sealed class SkipAutoInitializationAttribute : Attribute
                {
                }
            }

            namespace Demo
            {
                [Fluentify.AutoInitializeWith(nameof(Create))]
                public sealed class WithInitialization
                {
                    public static WithInitialization Create() => new WithInitialization();
                }

                [Fluentify.SkipAutoInitialization]
                [Fluentify.AutoInitializeWith(nameof(Create))]
                public sealed class Skipped
                {
                    public static Skipped Create() => new Skipped();
                }

                [Fluentify.AutoInitializeWith("Missing")]
                public sealed class Missing
                {
                }
            }
            """);

        return CSharpCompilation.Create(
            "Fluentify.Tests",
            [tree],
            GetReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static ImmutableArray<MetadataReference> GetReferences()
    {
        return
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
        ];
    }
}