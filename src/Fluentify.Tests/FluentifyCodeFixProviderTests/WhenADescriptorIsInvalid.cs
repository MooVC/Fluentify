namespace Fluentify.FluentifyCodeFixProviderTests;

public sealed class WhenADescriptorIsInvalid
{
    [Test]
    public async Task GivenALowercaseLiteralThenCapitalizationPreservesCollectionOptions()
    {
        // Arrange
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = CreateClass("""{|FLTFY04:value: "including"|}"""),
            FixedCode = CreateClass("value: \"Including\""),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    [Arguments("nameof(including)")]
    [Arguments("\"include_items\"")]
    public async Task GivenANonLiteralOrInvalidCharactersThenNoRenameIsOffered(string expression)
    {
        // Arrange
        string source = CreateClass($"{{|FLTFY04:{expression}|}}");
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = source,
            FixedCode = source,
            NumberOfIncrementalIterations = 0,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenANameUsedByAnotherDescriptorThenNoRenameIsOffered()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Actor
            {
                [Descriptor("Named")]
                public string Name { get; set; }

                [Descriptor({|FLTFY04:"named"|})]
                public int Age { get; set; }
            }
            """;
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = Source,
            FixedCode = Source,
            NumberOfIncrementalIterations = 0,
        };

        // Act & Assert
        await test.RunAsync();
    }

    private static string CreateClass(string argument)
    {
        return $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Order
            {
                private const string including = "including";

                [Descriptor({{argument}}, Replace = "ReplaceItems", Clear = "ClearItems")]
                public string[] Items { get; set; }
            }
            """;
    }
}