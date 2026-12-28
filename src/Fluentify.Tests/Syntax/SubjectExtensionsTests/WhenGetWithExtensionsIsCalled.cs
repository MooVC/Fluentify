namespace Fluentify.Syntax.SubjectExtensionsTests;

using Fluentify.Model;
using Microsoft.CodeAnalysis;
using static Fluentify.Syntax.SubjectExtensions_Resources;

public sealed class WhenGetWithExtensionsIsCalled
{
    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SubjectExtensions.GetWithExtensions(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("subject");
        exception.Message.ShouldStartWith(GetWithExtensionsSubjectRequired);
    }

    [Test]
    public void GivenInternalSubjectWithReservedAndSubjectPropertiesThenEscapedParametersAreGenerated()
    {
        // Arrange
        var subject = new Subject
        {
            Accessibility = Accessibility.Internal,
            Name = "Sample",
            Properties =
            [
                new Property
                {
                    Kind = new()
                    {
                        Type = new()
                        {
                            Name = "int",
                        },
                    },
                    Name = "Class",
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
                    Name = "Subject",
                },
            ],
            Type = new()
            {
                Name = "global::Demo.Sample",
            },
        };

        // Act
        string result = subject.GetWithExtensions();

        // Assert
        result.ShouldContain("internal static partial class SampleExtensions");
        result.ShouldContain("With(this global::Demo.Sample subject,");
        result.ShouldContain("global::System.Func<int> @class = default");
        result.ShouldContain("global::System.Func<int> subject1 = default");
        result.ShouldContain("Class = @classValue");
        result.ShouldContain("Subject = subject1Value");
    }
}