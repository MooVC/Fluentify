namespace Fluentify.FluentifyCodeFixProviderTests;

using Fluentify.CodeFixes;
using Light.GuardClauses.Exceptions;
using static Fluentify.CodeFixes.FluentifyCodeFixProvider_Resources;

public sealed class WhenRegisterCodeFixesAsyncIsCalled
{
    [Test]
    public async Task GivenDefaultContextThenArgumentDefaultExceptionIsThrown()
    {
        // Arrange
        var provider = new FluentifyCodeFixProvider();

        // Act
        Func<Task> act = () => provider.RegisterCodeFixesAsync(default);

        // Assert
        ArgumentDefaultException exception = await act.ShouldThrowAsync<ArgumentDefaultException>();
        exception.ParamName.ShouldBe("context");
        exception.Message.ShouldStartWith(RegisterCodeFixesContextRequired);
    }
}