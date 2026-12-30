namespace Fluentify.Console.Record.InvitationTests;

public sealed class WhenWithoutResponseIsCalled
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void GivenAResponseThenTheCopyBecomesUnansweredAndCanBeAcceptedAgain(bool response)
    {
        // Arrange
        var original = new Invitation("Sam", response);

        // Act
        Invitation cleared = original.WithoutResponse();
        Invitation accepted = cleared.Accept();

        // Assert
        original.IsAccepted.ShouldBe(response);
        cleared.ShouldNotBeSameAs(original);
        cleared.Recipient.ShouldBe(original.Recipient);
        cleared.IsAccepted.ShouldBeNull();
        accepted.IsAccepted.ShouldBe(true);
    }

    [Test]
    public void GivenANullSubjectThenTheGuardIdentifiesTheSubject()
    {
        // Arrange
        Invitation? subject = default;

        // Act
        Func<Invitation> act = () => subject!.WithoutResponse();

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }
}