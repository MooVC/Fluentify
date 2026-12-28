namespace Fluentify.Syntax.SubjectExtensionsTests;

using Fluentify.Model;

public sealed class WhenGetConstructorIsCalled
{
    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SubjectExtensions.GetConstructor(null!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("subject");
        exception.Message.ShouldStartWith(SubjectExtensions_GetConstructor_Resources.GetConstructorSubjectRequired);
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
        exception.Message.ShouldBe(string.Format(SubjectExtensions_GetConstructor_Resources.ConstructorNestingUnsupported, Declaration));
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