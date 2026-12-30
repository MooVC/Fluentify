namespace Fluentify.FluentifyCodeFixProviderTests;

public sealed class WhenAnAttributeIsRedundant
{
    [Test]
    [Arguments("FLTFY14", "AllowNull", "string?")]
    [Arguments("FLTFY15", "MaybeNull", "string?")]
    [Arguments("FLTFY16", "DisallowNull", "string")]
    public async Task GivenARedundantNullabilityAnnotationThenOnlyThatAttributeIsRemoved(string id, string attribute, string type)
    {
        // Arrange
        var test = new CodeFixTest<NullabilityAttributeAnalyzer>
        {
            TestCode = CreateProperty($"[{{|{id}:{attribute}|}}, Hide]", type),
            FixedCode = CreateProperty("[Hide]", type),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenADescriptorOnAnIgnoredPropertyThenTheIgnoreAttributeIsRetained()
    {
        // Arrange
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = CreateProperty("""[Ignore, {|FLTFY02:Descriptor("Named")|}]"""),
            FixedCode = CreateProperty("[Ignore]"),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenAHiddenIgnoredPropertyThenTheIgnoreAttributeIsRetained()
    {
        // Arrange
        var test = new CodeFixTest<HideAttributeAnalyzer>
        {
            TestCode = CreateProperty("[{|FLTFY12:Hide|}, Ignore]"),
            FixedCode = CreateProperty("[Ignore]"),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenAnAliasedIgnoreOnAReadOnlyPropertyThenOtherAttributesArePreserved()
    {
        // Arrange
        var test = new CodeFixTest<IgnoreAttributeAnalyzer>
        {
            TestCode = """
                using Fluentify;
                using Omit = Fluentify.IgnoreAttribute;

                [Fluentify]
                public sealed class Actor
                {
                    {|FLTFY06:[Hide, Omit]
                    public string Name => string.Empty;|}
                }
                """,
            FixedCode = """
                using Fluentify;
                using Omit = Fluentify.IgnoreAttribute;

                [Fluentify]
                public sealed class Actor
                {
                    [Hide]
                    public string Name => string.Empty;
                }
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenDefaultDescriptorsThenFixAllRemovesEachListAndPreservesDocumentation()
    {
        // Arrange
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = """
                using Fluentify;

                [Fluentify]
                public sealed class Actor
                {
                    /// <summary>Gets or sets the display name.</summary>
                    [{|FLTFY07:Descriptor("WithName")|}]
                    public string Name { get; set; }

                    [{|FLTFY07:Descriptor("WithAge")|}]
                    public int Age { get; set; }
                }
                """,
            FixedCode = """
                using Fluentify;

                [Fluentify]
                public sealed class Actor
                {
                    /// <summary>Gets or sets the display name.</summary>
                    public string Name { get; set; }

                    public int Age { get; set; }
                }
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    [Arguments("[property: Descriptor(\"WithName\")] [param: Descriptor(\"Named\")]", "")]
    [Arguments("[Descriptor(\"Named\")]", "[Descriptor(\"WithName\")] public string Name { get; init; } = Name;")]
    public async Task GivenAPropertyOverridingAParameterDescriptorThenThePropertyDescriptorIsPreserved(string attributes, string property)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed partial record User({{attributes}} string Name)
            {
                {{property}}

                public User Change() => this.WithName("Sam");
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
    [Arguments("T", "bool", "")]
    [Arguments("T", "bool", "where T : System.IComparable<T>")]
    [Arguments("T", "bool", "where T : System.IEquatable<bool>")]
    [Arguments("T", "bool", "where T : struct, System.IConvertible")]
    [Arguments("T?", "bool?", "where T : struct")]
    public async Task GivenABooleanSpecializationThenTheInheritedDescriptorIsPreserved(string type, string specialized, string constraint)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Option<T>([Descriptor("WithValue")] {{type}} Value) {{constraint}};

            [Fluentify]
            public sealed partial record Flag({{specialized}} Value) : Option<bool>(Value)
            {
                public Flag Enable() => this.WithValue(true);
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
    [Arguments("sealed", "")]
    [Arguments("", "where T : class")]
    [Arguments("", "where T : System.IDisposable")]
    [Arguments("", "where T : struct, System.Enum")]
    [Arguments("", "where T : System.IComparable<int>")]
    [Arguments("", "where T : System.Collections.Generic.IEnumerable<T>")]
    public async Task GivenAStableGenericDefaultThenTheRedundantDescriptorCanBeRemoved(string modifier, string constraint)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public {{modifier}} partial record Option<T>([{|FLTFY07:Descriptor("WithValue")|}] T Value) {{constraint}};
            """;
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = source,
            FixedCode = source.Replace("""[{|FLTFY07:Descriptor("WithValue")|}] """, string.Empty, StringComparison.Ordinal),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenAMissingFactoryThenTheInvalidReferenceCanBeRemoved()
    {
        // Arrange
        var test = new CodeFixTest<AutoInitializeWithAttributeAnalyzer>
        {
            TestCode = """
                using Fluentify;

                [{|FLTFY09:AutoInitializeWith("Missing")|}]
                public sealed class Actor { }
                """,
            FixedCode = """
                using Fluentify;

                public sealed class Actor { }
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenASkippedFactoryThenOnlyTheFactoryAttributeIsRemoved()
    {
        // Arrange
        var test = new CodeFixTest<SkipAutoInitializationAttributeAnalyzer>
        {
            TestCode = """
                using Fluentify;

                [SkipAutoInitialization, {|FLTFY10:AutoInitializeWith(nameof(Create))|}]
                public sealed class Actor
                {
                    public static Actor Create() => new Actor();
                }
                """,
            FixedCode = """
                using Fluentify;

                [SkipAutoInitialization]
                public sealed class Actor
                {
                    public static Actor Create() => new Actor();
                }
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenARedundantInlineDescriptorThenTheNextParameterAndCommentsArePreserved()
    {
        // Arrange
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = """
                using Fluentify;

                [Fluentify]
                public partial record Actor([{|FLTFY07:Descriptor("WithName")|}] string Name, /* age */ int Age);
                """,
            FixedCode = """
                using Fluentify;

                [Fluentify]
                public partial record Actor(string Name, /* age */ int Age);
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenAFactoryOnAPropertyThenSkippingTheContainingTypeDoesNotRemoveIt()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [SkipAutoInitialization]
            public sealed class Actor
            {
                [{|FLTFY10:AutoInitializeWith(nameof(Create))|}]
                public Actor Partner { get; set; }

                public static Actor Create() => new Actor();
            }
            """;
        var test = new CodeFixTest<SkipAutoInitializationAttributeAnalyzer>
        {
            TestCode = Source,
            FixedCode = Source,
            NumberOfIncrementalIterations = 0,
        };

        // Act & Assert
        await test.RunAsync();
    }

    private static string CreateProperty(string attributes, string type = "string")
    {
        return $$"""
            #nullable enable
            using System.Diagnostics.CodeAnalysis;
            using Fluentify;

            [Fluentify]
            public sealed class Actor
            {
                {{attributes}}
                public {{type}} Name { get; set; } = string.Empty;
            }
            """;
    }
}