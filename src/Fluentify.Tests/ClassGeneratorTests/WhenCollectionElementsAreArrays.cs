namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using static Fluentify.ClassGeneratorTests.CollectionUpdateTests;

public sealed class WhenCollectionElementsAreArrays
{
    [Test]
    [Arguments("int[]")]
    [Arguments("int[,]")]
    [Arguments("int[,,]")]
    public async Task GivenAListOfArraysThenTheParamsDimensionComesFirst(string element)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor(Replace = "ReplacePages", Clear = "ClearPages")]
                public List<{{element}}> Pages { get; set; }

                public Settings Update({{element}} page) => this
                    .WithPages(page)
                    .ReplacePages(page)
                    .ClearPages();
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        foreach (string name in new[] { "WithPages", "ReplacePages" })
        {
            IMethodSymbol method = extensions
                .GetMembers(name)
                .OfType<IMethodSymbol>()
                .ShouldHaveSingleItem();
            method.Parameters[1].IsParams.ShouldBeTrue();
            IArrayTypeSymbol values = method.Parameters[1].Type.ShouldBeAssignableTo<IArrayTypeSymbol>();
            values.IsSZArray.ShouldBeTrue();
            values.ElementType
                .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                .ShouldBe(element);
        }
    }

    [Test]
    [Arguments("int[,]")]
    [Arguments("int[,,]")]
    [Arguments("int[,][]")]
    public async Task GivenARectangularOuterArrayThenCollectionDescriptorsAreRejectedAndTheSetterSurvives(string array)
    {
        // Arrange
        const string Attribute = "Descriptor(Clear = \"ClearPages\")";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{Attribute}}]
                public {{array}} Pages { get; set; }

                public Settings Update({{array}} pages) => this.WithPages(pages);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, source, Attribute);
        IMethodSymbol setter = extensions
            .GetMembers("WithPages")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        setter.Parameters[1].IsParams.ShouldBeFalse();
        setter.Parameters[1].Type
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            .ShouldBe(array);
    }
}