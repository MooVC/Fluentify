namespace Fluentify.FluentifyCodeFixProviderTests;

public sealed class WhenATypeRequiresAnUpdate
{
    [Test]
    public async Task GivenARecordWithAPrivateParameterlessConstructorThenNoPartialFixIsOffered()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed record {|FLTFY08:Actor|}(string Name)
            {
                private Actor() : this("Guest") { }
            }
            """;
        var test = new CodeFixTest<RecordAnalyzer>
        {
            TestCode = Source,
            FixedCode = Source,
            NumberOfIncrementalIterations = 0,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    [Arguments("new Actor()")]
    [Arguments("new()")]
    public async Task GivenAnOptionalConstructorInUseThenMakingTheRecordPartialCannotRedirectConstruction(string creation)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed record {|FLTFY08:Actor|}(string Name = "Guest");

            public static class Caller
            {
                public static Actor Create() => {{creation}};
            }
            """;
        var test = new CodeFixTest<RecordAnalyzer>
        {
            TestCode = source,
            FixedCode = source,
            NumberOfIncrementalIterations = 0,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenANestedRecordThenTheRecordAndEnclosingTypeBecomePartial()
    {
        // Arrange
        var test = new CodeFixTest<RecordAnalyzer>
        {
            TestCode = """
                using Fluentify;

                public static class Container
                {
                    [Fluentify]
                    public sealed record {|FLTFY08:Actor|}(string Name);
                }
                """,
            FixedCode = """
                using Fluentify;

                public static partial class Container
                {
                    [Fluentify]
                    public sealed partial record Actor(string Name);
                }
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenARecordWithoutModifiersThenTheAttributeStaysAbovePartial()
    {
        // Arrange
        var test = new CodeFixTest<RecordAnalyzer>
        {
            TestCode = """
                using Fluentify;

                [Fluentify]
                record {|FLTFY08:Actor|}(string Name);
                """,
            FixedCode = """
                using Fluentify;

                [Fluentify]
                partial record Actor(string Name);
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenMultipleMissingDescriptorsThenFixAllAddsFluentifyOnce()
    {
        // Arrange
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            CodeActionEquivalenceKey = "AddFluentifyAttribute",
            TestCode = """
                using Fluentify;

                public sealed class Actor
                {
                    [{|FLTFY03:Descriptor("Named")|}]
                    public string Name { get; set; }

                    [{|FLTFY03:Descriptor("Aged")|}]
                    public int Age { get; set; }
                }
                """,
            FixedCode = """
                using Fluentify;

                [Fluentify]
                public sealed class Actor
                {
                    [Descriptor("Named")]
                    public string Name { get; set; }

                    [Descriptor("Aged")]
                    public int Age { get; set; }
                }
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenARecordParameterWithIgnoreThenTheContainingRecordIsAnnotated()
    {
        // Arrange
        var test = new CodeFixTest<IgnoreAttributeAnalyzer>
        {
            CodeActionEquivalenceKey = "AddFluentifyAttribute",
            TestCode = """
                using Fluentify;

                public sealed partial record Actor([{|FLTFY05:Ignore|}] string Name, int Age);
                """,
            FixedCode = """
                using Fluentify;

                [Fluentify]
                public sealed partial record Actor([Ignore] string Name, int Age);
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenAQualifiedHideAttributeThenTheFixWorksWithoutAnImport()
    {
        // Arrange
        var test = new CodeFixTest<HideAttributeAnalyzer>
        {
            CodeActionEquivalenceKey = "AddFluentifyAttribute",
            TestCode = """
                public sealed class Actor
                {
                    [{|FLTFY11:Fluentify.Hide|}]
                    public int Age { get; set; }
                }
                """,
            FixedCode = """
                [Fluentify.Fluentify]
                public sealed class Actor
                {
                    [Fluentify.Hide]
                    public int Age { get; set; }
                }
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }
}