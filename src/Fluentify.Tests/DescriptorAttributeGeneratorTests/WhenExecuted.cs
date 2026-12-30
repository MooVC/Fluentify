namespace Fluentify.DescriptorAttributeGeneratorTests;

using Fluentify.Snippets;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;

[MethodDataSource(typeof(Frameworks), nameof(Frameworks.DefaultCases))]
public sealed class WhenExecuted
    : GeneratorTests<DescriptorAttributeGenerator>
{
    public WhenExecuted(ReferenceAssemblies assembly, LanguageVersion language)
        : base(assembly, language)
    {
    }

    [Test]
    public async Task GivenAnAssemblyThenTheAttributeIsGenerated()
    {
        // Arrange
        Attributes.Descriptor.IsExpectedIn(TestState);

        // Act & Assert
        await ActAndAssertAsync();
    }

    [Test]
    public async Task GivenCollectionMethodNamesThenPropertiesAndParametersAcceptEitherOrBothNames()
    {
        // Arrange
        TestCode = """
            namespace Demo
            {
                using Fluentify;

                public sealed class Order
                {
                    public Order([Descriptor(Clear = "ClearTags")] string[] tags)
                    {
                        Tags = tags;
                    }

                    [Descriptor("Including", Replace = "ReplaceLines", Clear = "ClearLines")]
                    public string[] Lines { get; set; }

                    [Descriptor(Replace = "ReplaceNotes")]
                    public string[] Notes { get; set; }

                    public string[] Tags { get; }
                }
            }
            """;

        Attributes.Descriptor.IsExpectedIn(TestState);

        // Act & Assert
        await ActAndAssertAsync();
    }
}