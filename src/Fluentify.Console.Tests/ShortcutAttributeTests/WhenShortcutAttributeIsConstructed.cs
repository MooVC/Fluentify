namespace Fluentify.Console.ShortcutAttributeTests;

public sealed class WhenShortcutAttributeIsConstructed
{
    [Test]
    public void GivenCollectionParametersThenTheDeclaredOrderIsRetained()
    {
        // Arrange
        string[] parameters = [nameof(DateTime.Month), nameof(DateTime.Day)];

        // Act
        var actual = new ShortcutAttribute("AddDate") { Parameters = parameters };

        // Assert
        actual.Name.ShouldBe("AddDate");
        actual.Parameters.ShouldBe(parameters);
        actual.Value.ShouldBeNull();
        actual.Configure.ShouldBeNull();
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(" \t")]
    public void GivenAnInvalidCollectionShortcutNameThenAnArgumentExceptionIsThrown(string? name)
    {
        // Arrange & Act
        Func<ShortcutAttribute> act = () => new ShortcutAttribute(name!);

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.GetType().ShouldBe(name is null ? typeof(ArgumentNullException) : typeof(ArgumentException));
        exception.ParamName.ShouldBe(nameof(name));
        exception.Message.ShouldStartWith("A shortcut name is required.");
    }

    [Test]
    public void GivenAnEnumThenTheTypedValueIsRetained()
    {
        // Arrange
        const string Name = "Monday";
        const DayOfWeek Value = DayOfWeek.Monday;

        // Act
        var actual = new ShortcutAttribute(Name, Value);

        // Assert
        actual.Name.ShouldBe(Name);
        actual.Value
            .ShouldBeOfType<DayOfWeek>()
            .ShouldBe(Value);
        actual.DeclaringType.ShouldBeNull();
        actual.MemberName.ShouldBeNull();
    }

    [Test]
    public void GivenAStaticMemberThenTheTypeAndMemberNameAreRetained()
    {
        // Arrange
        const string Name = "Today";
        const string MemberName = nameof(DateTime.Today);

        // Act
        var actual = new ShortcutAttribute(Name, typeof(DateTime), MemberName);

        // Assert
        actual.Name.ShouldBe(Name);
        actual.DeclaringType.ShouldBe(typeof(DateTime));
        actual.MemberName.ShouldBe(MemberName);
        actual.Value.ShouldBeNull();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void GivenNullNameThenArgumentNullExceptionIsThrown(bool useMember)
    {
        // Arrange & Act
        Func<ShortcutAttribute> act = () => Create(default!, useMember);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("name");
        exception.Message.ShouldStartWith("A shortcut name is required.");
    }

    [Test]
    [Arguments("", false)]
    [Arguments("", true)]
    [Arguments(" \t", false)]
    [Arguments(" \t", true)]
    public void GivenBlankNameThenArgumentExceptionIsThrown(string name, bool useMember)
    {
        // Arrange & Act
        Func<ShortcutAttribute> act = () => Create(name, useMember);

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe(nameof(name));
        exception.Message.ShouldStartWith("A shortcut name is required.");
    }

    [Test]
    public void GivenNullValueThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Func<ShortcutAttribute> act = () => new ShortcutAttribute("Monday", default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("value");
        exception.Message.ShouldStartWith("A shortcut value is required.");
    }

    [Test]
    public void GivenNullDeclaringTypeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Func<ShortcutAttribute> act = () => new ShortcutAttribute("Today", default!, nameof(DateTime.Today));

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("declaringType");
        exception.Message.ShouldStartWith("The type declaring the shortcut member is required.");
    }

    [Test]
    public void GivenNullMemberNameThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Func<ShortcutAttribute> act = () => new ShortcutAttribute("Today", typeof(DateTime), default!);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("memberName");
        exception.Message.ShouldStartWith("A shortcut member name is required.");
    }

    [Test]
    [Arguments("")]
    [Arguments(" \t")]
    public void GivenBlankMemberNameThenArgumentExceptionIsThrown(string memberName)
    {
        // Arrange & Act
        Func<ShortcutAttribute> act = () => new ShortcutAttribute("Today", typeof(DateTime), memberName);

        // Assert
        ArgumentException exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe(nameof(memberName));
        exception.Message.ShouldStartWith("A shortcut member name is required.");
    }

    private static ShortcutAttribute Create(string name, bool useMember)
    {
        return useMember
            ? new ShortcutAttribute(name, typeof(DateTime), nameof(DateTime.Today))
            : new ShortcutAttribute(name, DayOfWeek.Monday);
    }
}