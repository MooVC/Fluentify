namespace Fluentify.Syntax.SyntaxNodeExtensionsTests;

using Light.GuardClauses.Exceptions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Fluentify.Syntax.SyntaxNodeExtensions_Resources;

public sealed class WhenGetParentIsCalled
{
    [Test]
    public void GivenNullSyntaxWhenUsingShortOverloadThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SyntaxNodeExtensions.GetParent<ClassDeclarationSyntax>(default!, default);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("syntax");
        exception.Message.ShouldStartWith(GetParentSyntaxRequired);
    }

    [Test]
    public void GivenDefaultContextWhenUsingShortOverloadThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SyntaxNodeExtensions.GetParent<ClassDeclarationSyntax>(SyntaxFactory.IdentifierName("Example"), default);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(GetParentContextRequired);
    }

    [Test]
    public void GivenNullSyntaxThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SyntaxNodeExtensions.GetParent<ClassDeclarationSyntax>(default!, default, out _);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("syntax");
        exception.Message.ShouldStartWith(GetParentSyntaxRequired);
    }

    [Test]
    public void GivenDefaultContextThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SyntaxNodeExtensions.GetParent<ClassDeclarationSyntax>(SyntaxFactory.IdentifierName("Example"), default, out _);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(GetParentContextRequired);
    }
}