namespace Fluentify.Syntax.SubjectExtensionsTests;

using Fluentify.Model;
using static Fluentify.Syntax.SubjectExtensions_Resources;

public sealed class WhenGetConstructorIsCalled
{
    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SubjectExtensions.GetConstructor(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("subject");
        exception.Message.ShouldStartWith(GetConstructorSubjectRequired);
    }

    [Test]
    public void GivenUnsupportedParentDeclarationThenInvalidOperationExceptionIsThrown()
    {
        // Arrange
        const string Declaration = "partial enum";
        var subject = new Subject
        {
            Name = "Example",
            Nesting = [new Nesting { Declaration = Declaration, Qualification = "Parent" }],
        };

        // Act
        Action act = () => subject.GetConstructor();

        // Assert
        InvalidOperationException exception = act.ShouldThrow<InvalidOperationException>();
        exception.Message.ShouldBe(string.Format(ConstructorNestingUnsupported, Declaration));
    }

    [Test]
    public void GivenANestedGenericRecordThenDelegationPreservesTheInitializerTextInAStringLiteral()
    {
        // Arrange
        const string Expected = """
            partial class Container<TKey>
            {
                partial record Entry<TValue>
                {
                    #pragma warning disable CS8604

                    #if NET7_0_OR_GREATER
                    [global::System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute]
                    #endif
                    public Entry()
                        : this(default(TKey), default(TValue), (string)(": base("))
                    {
                    }

                    #pragma warning restore CS8604
                }
            }
            """;

        var subject = new Subject
        {
            ConstructorArguments = ["default(TKey)", "default(TValue)", "(string)(\": base(\")"],
            Generics = [new Generic { Name = "TValue" }],
            IsPartial = true,
            IsRecord = true,
            Name = "Entry",
            Nesting =
            [
                new Nesting
                {
                    Declaration = "partial class",
                    Generics = [new Generic { Name = "TKey" }],
                    Name = "Container",
                    Qualification = "Container<TKey>",
                },
            ],
        };

        // Act
        string result = subject.GetConstructor();

        // Assert
        result.ShouldBe(Expected);
    }

    [Test]
    public void GivenSubjectWithNoPropertiesThenReturnsDefaultConstructor()
    {
        // Arrange
        const string Expected = """
            partial record TestClass
            {
                #pragma warning disable CS8604

                #if NET7_0_OR_GREATER
                [global::System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute]
                #endif
                public TestClass()
                    : this()
                {
                }

                #pragma warning restore CS8604
            }
            """;

        var subject = new Subject
        {
            Name = "TestClass",
            Properties = [],
        };

        // Act
        string result = subject.GetConstructor();

        // Assert
        result.ShouldBe(Expected);
    }

    [Test]
    public void GivenSubjectWithPropertiesThenReturnsConstructorWithDefaultInitializers()
    {
        // Arrange
        const string Expected = """
            partial record TestClass
            {
                #pragma warning disable CS8604

                #if NET7_0_OR_GREATER
                [global::System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute]
                #endif
                public TestClass()
                    : this(default(string), default(int))
                {
                }

                #pragma warning restore CS8604
            }
            """;

        var subject = new Subject
        {
            Name = "TestClass",
            Properties =
            [
                new Property
                {
                    Kind = new()
                    {
                        Type = new()
                        {
                            Name = "string",
                        },
                    },
                    Name = "Property1",
                },
                new Property
                {
                    Kind = new()
                    {
                        Type = new()
                        {
                            Name = "int",
                        },
                    },
                    Name = "Property2",
                },
            ],
        };

        // Act
        string result = subject.GetConstructor();

        // Assert
        result.ShouldBe(Expected);
    }
}