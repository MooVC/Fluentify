namespace Fluentify.Syntax.SyntaxNodeExtensionsTests;

using Light.GuardClauses.Exceptions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

public sealed class WhenGetParentIsCalled
{
    [Test]
    public void GivenNullSyntaxWhenUsingShortOverloadThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SyntaxNodeExtensions.GetParent<ClassDeclarationSyntax>(null!, default);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("syntax");
        exception.Message.ShouldStartWith(SyntaxNodeExtensions_GetParent_Resources.GetParentSyntaxRequired);
    }

    [Test]
    public void GivenDefaultContextWhenUsingShortOverloadThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SyntaxNodeExtensions.GetParent<ClassDeclarationSyntax>(SyntaxFactory.IdentifierName("Example"), default);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(SyntaxNodeExtensions_GetParent_Resources.GetParentContextRequired);
    }

    [Test]
    public void GivenNullSyntaxThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SyntaxNodeExtensions.GetParent<ClassDeclarationSyntax>(null!, default, out _);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("syntax");
        exception.Message.ShouldStartWith(SyntaxNodeExtensions_GetParent_Resources.GetParentSyntaxRequired);
    }

    [Test]
    public void GivenDefaultContextThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => SyntaxNodeExtensions.GetParent<ClassDeclarationSyntax>(SyntaxFactory.IdentifierName("Example"), default, out _);

        // Assert
        ArgumentDefaultException exception = act.ShouldThrow<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(SyntaxNodeExtensions_GetParent_Resources.GetParentContextRequired);
    }
}