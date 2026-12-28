namespace Fluentify.Syntax.SubjectExtensionsTests;

using Fluentify.Model;
using static Fluentify.Syntax.SubjectExtensions_Resources;

public sealed class WhenGetExtensionNameIsCalled
{
    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SubjectExtensions.GetExtensionClassName(default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("subject");
        exception.Message.ShouldStartWith(GetExtensionClassNameSubjectRequired);
    }

    [Test]
    public void GivenNestedSubjectThenCompositeNameIsReturned()
    {
        // Arrange
        const string Expected = "Level1Level2Level3Extensions";

        var subject = new Subject
        {
            Name = "Level3",
            Nesting =
            [
                new Nesting
                {
                    Name = "Level1",
                },
                new Nesting
                {
                    Name = "Level2",
                },
            ],
        };

        // Act
        string result = subject.GetExtensionClassName();

        // Assert
        result.ShouldBe(Expected);
    }

    [Test]
    public void GivenTopLevelSubjectThenSubjectNameIsReturned()
    {
        // Arrange
        const string Expected = "Level3Extensions";

        var subject = new Subject
        {
            Name = "Level3",
        };

        // Act
        string result = subject.GetExtensionClassName();

        // Assert
        result.ShouldBe(Expected);
    }
}