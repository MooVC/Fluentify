namespace Fluentify.FluentifyCodeFixProviderTests;

using Microsoft.CodeAnalysis.Testing;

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
    [Arguments("{|FLTFY04:\"update\"|}")]
    [Arguments("\"Update\"")]
    public async Task GivenACompetingDerivedDescriptorThenCapitalizationIsWithheld(string descriptor)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person([Descriptor({|FLTFY04:"update"|})] int Age);

            [Fluentify]
            public sealed partial record User(int Age, [Descriptor({{descriptor}})] string Name) : Person(Age);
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
    [Arguments("user.WithName(\"Sam\")")]
    [Arguments("UserExtensions.WithName(user, \"Sam\")")]
    public async Task GivenAnExistingSetterCallInAnotherFileThenCapitalizationIsWithheld(string call)
    {
        // Arrange
        const string Declaration = """
            using Fluentify;

            [Fluentify]
            public sealed partial record User([Descriptor({|FLTFY04:"named"|})] string Name);
            """;
        string caller = $$"""
            public static class Caller
            {
                public static User Change(User user) => {{call}};
            }
            """;
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            NumberOfIncrementalIterations = 0,
            TestState = { Sources = { Declaration, caller } },
            FixedState = { Sources = { Declaration, caller } },
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenAnAlternativeExtensionThenCapitalizationCannotSilentlyRedirectTheCall()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class User
            {
                [Descriptor({|FLTFY04:"named"|})]
                public string Name { get; set; }

                public User Change() => this.WithName("Sam");
            }

            public static class Other
            {
                public static User WithName(this User user, object name) => user;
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

    [Test]
    public async Task GivenACallOnADerivedRecordThenTheBaseDescriptorIsPreserved()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public partial record Person([Descriptor({|FLTFY04:"named"|})] string Name);

            [Fluentify]
            public sealed partial record User(string Name) : Person(Name)
            {
                public User Change() => this.WithName("Sam");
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

    [Test]
    [Arguments("private")]
    [Arguments("protected")]
    public async Task GivenAnInaccessibleShadowThenTheInheritedSetterCallStillBlocksCapitalization(string visibility)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public class Person
            {
                [Descriptor({|FLTFY04:"named"|})]
                public string Name { get; set; }
            }

            [Fluentify]
            public class User : Person
            {
                {{visibility}} new string Name => base.Name;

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
    [Arguments("Name", "public class Name<T> { }")]
    [Arguments("get_Other", "public string Other { get; set; }")]
    public async Task GivenANonHidingMemberThenTheInheritedSetterCallStillBlocksCapitalization(string property, string member)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public class Person
            {
                [Descriptor({|FLTFY04:"named"|})]
                public string {{property}} { get; set; }
            }

            [Fluentify]
            public class User : Person
            {
                {{member}}

                public User Change() => this.With{{property}}("Sam");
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
    [Arguments("", "WithName")]
    [Arguments("[Descriptor(\"Named\")]", "Named")]
    public async Task GivenAHiddenBasePropertyThenTheDerivedSetterDoesNotBlockCapitalization(string attribute, string setter)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public class Person
            {
                [Descriptor({|FLTFY04:"named"|})]
                public string Name { get; set; }
            }

            [Fluentify]
            public sealed class User : Person
            {
                {{attribute}}
                public new string Name { get; set; }

                public User Change() => this.{{setter}}("Sam");
            }
            """;
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = source,
            FixedCode = source.Replace("""{|FLTFY04:"named"|}""", "\"Named\"", StringComparison.Ordinal),
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenACallToANullableBooleanSetterThenCapitalizationIsWithheld()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed partial record User([Descriptor({|FLTFY04:"activate"|})] bool? Active)
            {
                public User Change() => UserExtensions.Active(this, true);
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

    [Test]
    public async Task GivenOneReferencedSetterThenFixAllCapitalizesOnlyTheUnusedSetter()
    {
        // Arrange
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            FixedState = { MarkupHandling = MarkupMode.Allow },
            TestCode = """
                using Fluentify;

                [Fluentify]
                public sealed partial record User(
                    [Descriptor({|FLTFY04:"named"|})] string Name,
                    [Descriptor({|FLTFY04:"aged"|})] int Age)
                {
                    public User Change() => this.WithName("Sam");
                }
                """,
            FixedCode = """
                using Fluentify;

                [Fluentify]
                public sealed partial record User(
                    [Descriptor({|FLTFY04:"named"|})] string Name,
                    [Descriptor("Aged")] int Age)
                {
                    public User Change() => this.WithName("Sam");
                }
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenOnlyGeneratedSetterCallsThenCapitalizationIsOffered()
    {
        // Arrange
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = """
                using Fluentify;

                [Fluentify]
                public sealed partial record User([Descriptor({|FLTFY04:"named"|}), Shortcut("Anon", "Anonymous")] string Name);
                """,
            FixedCode = """
                using Fluentify;

                [Fluentify]
                public sealed partial record User([Descriptor("Named"), Shortcut("Anon", "Anonymous")] string Name);
                """,
        };

        // Act & Assert
        await test.RunAsync();
    }

    [Test]
    public async Task GivenDistinctInheritedDescriptorsThenFixAllCapitalizesBothNames()
    {
        // Arrange
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            TestCode = """
                using Fluentify;

                [Fluentify]
                public partial record Person([Descriptor({|FLTFY04:"aged"|})] int Age);

                [Fluentify]
                public sealed partial record User(int Age, [Descriptor({|FLTFY04:"named"|})] string Name) : Person(Age);
                """,
            FixedCode = """
                using Fluentify;

                [Fluentify]
                public partial record Person([Descriptor("Aged")] int Age);

                [Fluentify]
                public sealed partial record User(int Age, [Descriptor("Named")] string Name) : Person(Age);
                """,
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

    [Test]
    [Arguments("object", "user.Named(\"Sam\")", false)]
    [Arguments("string", "user.Named(\"Sam\")", false)]
    [Arguments("object", "user.Named(\"Sam\")", true)]
    [Arguments("string", "user.Named(\"Sam\")", true)]
    [Arguments("object", "new System.Func<string, User>(user.Named)(\"Sam\")", false)]
    public async Task GivenAnExtensionImportedOnlyByTheCallerThenCapitalizationPreservesItsBinding(
        string parameter,
        string call,
        bool includeSafeFix)
    {
        // Arrange
        const string Age = """[Descriptor({|FLTFY04:"aged"|})] public int Age { get; set; }""";
        string declaration = $$"""
            using Fluentify;

            namespace Model
            {
                [Fluentify]
                public sealed class User
                {
                    [Descriptor({|FLTFY04:"named"|})]
                    public string Name { get; set; }

                    {{(includeSafeFix ? Age : string.Empty)}}
                }
            }
            """;
        string caller = $$"""
            namespace Other
            {
                public static class Extensions
                {
                    public static Model.User Named(this Model.User user, {{parameter}} value) => user;
                }
            }

            namespace Client
            {
                using Model;
                using Other;

                public static class Caller
                {
                    public static User Change(User user) => {{call}};
                }
            }
            """;
        string expected = declaration.Replace("""{|FLTFY04:"aged"|}""", "\"Aged\"", StringComparison.Ordinal);
        var test = new CodeFixTest<DescriptorAttributeAnalyzer>
        {
            NumberOfIncrementalIterations = includeSafeFix ? 1 : 0,
            TestState = { Sources = { declaration, caller } },
            FixedState = { MarkupHandling = MarkupMode.Allow, Sources = { expected, caller } },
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