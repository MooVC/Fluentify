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
    [Arguments("\"orderExtensions\"")]
    public async Task GivenAnUnsafeDescriptorThenNoRenameIsOffered(string expression)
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
    [Arguments("\"Named\"")]
    [Arguments("{|FLTFY04:\"named\"|}")]
    public async Task GivenANameUsedByAnotherDescriptorOrItsFixThenNoRenameIsOffered(string descriptor)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Actor
            {
                [Descriptor({{descriptor}})]
                public string Name { get; set; }

                [Descriptor({|FLTFY04:"named"|})]
                public int Age { get; set; }
            }
            """;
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
    public async Task GivenDistinctLowercaseDescriptorsThenFixAllCapitalizesEachName()
    {
        // Arrange
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = """
                using Fluentify;

                [Fluentify]
                public sealed partial record Actor(
                    [Descriptor({|FLTFY04:"named"|})] string Name,
                    [Descriptor({|FLTFY04:"aged"|})] int Age);
                """,
            FixedCode = """
                using Fluentify;

                [Fluentify]
                public sealed partial record Actor(
                    [Descriptor("Named")] string Name,
                    [Descriptor("Aged")] int Age);
                """,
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