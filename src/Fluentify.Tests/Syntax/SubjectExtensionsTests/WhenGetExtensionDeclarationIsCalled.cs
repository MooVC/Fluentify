namespace Fluentify.Syntax.SubjectExtensionsTests;

using Fluentify.Model;
using MooVC.Syntax.CSharp;
using static Fluentify.Syntax.SubjectExtensions_Resources;
using Generic = Fluentify.Model.Generic;

public sealed class WhenGetExtensionDeclarationIsCalled
{
    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SubjectExtensions.GetExtensionDeclaration(default!, "Example");

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("subject");
        exception.Message.ShouldStartWith(GetExtensionDeclarationSubjectRequired);
    }

    [Test]
    public void GivenNullNameThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SubjectExtensions.GetExtensionDeclaration(new(), default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(GetExtensionDeclarationNameRequired);
    }

    [Test]
    [Arguments("")]
    [Arguments("  ")]
    public void GivenBlankNameThenArgumentExceptionIsThrown(string name)
    {
        // Arrange & Act
        Action act = () => SubjectExtensions.GetExtensionDeclaration(new(), name);

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith(GetExtensionDeclarationNameRequired);
    }

    [Test]
    [Arguments("struct")]
    [Arguments("unmanaged")]
    public void GivenContainingAndSubjectTypeParametersThenPreservesConstraintOrder(string constraint)
    {
        var subject = new Subject
        {
            Nesting =
            [
                new Nesting
                {
                    Generics = [new Generic { Name = "T", Constraints = ["class", "global::System.IComparable<T>", "new()"] }],
                },
            ],
            Generics =
            [
                new Generic { Name = "U", Constraints = [constraint] },
                new Generic { Name = "V" },
            ],
        };

        Declaration declaration = subject.GetExtensionDeclaration("With");

        declaration
            .ToSnippet(Configuration.Options)
            .ToString()
            .ShouldBe("With<T, U, V>");
        declaration.Arguments[0]
            .ToSnippet(Configuration.Options.Types.Qualifications)
            .ToString()
            .ShouldBe("where T : class, global::System.IComparable<T>, new()");
        declaration.Arguments[1]
            .ToSnippet(Configuration.Options.Types.Qualifications)
            .ToString()
            .ShouldBe($"where U : {constraint}");
        declaration.Arguments[2].Constraints.ShouldBeEmpty();
    }
}