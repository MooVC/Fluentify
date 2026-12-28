namespace Fluentify.Console.Class.MutationTests;

public sealed class WhenIsCreationalIsCalled
{
    [Test]
    public void GivenAHiddenDescriptorThenOnlyTheShortcutsArePublic()
    {
        // Arrange
        var original = new Mutation();
        Func<Mutation, Mutation> create = MutationExtensions.IsCreational;
        Func<Mutation, Mutation> transition = MutationExtensions.IsTransitional;
        Func<Mutation, MutationKind, Mutation> setType = MutationExtensions.OfType;

        // Act
        Mutation created = original.IsCreational();
        Mutation transitioned = created.IsTransitional();

        // Assert
        typeof(MutationExtensions).IsPublic.ShouldBeTrue();
        create.Method.IsPublic.ShouldBeTrue();
        transition.Method.IsPublic.ShouldBeTrue();
        setType.Method.IsAssembly.ShouldBeTrue();
        original.Type.ShouldBeSameAs(MutationKind.Transitional);
        created.Type.ShouldBeSameAs(MutationKind.Creational);
        transitioned.Type.ShouldBeSameAs(MutationKind.Transitional);
    }

    [Test]
    public void GivenANamedMutationThenTheShortcutAppliesTheSameChangeAsTheDescriptor()
    {
        // Arrange
        const string MutationName = "Register";
        var original = new Mutation
        {
            Name = MutationName,
        };

        // Act
        Mutation actual = original.IsCreational();
        Mutation expected = original.OfType(MutationKind.Creational);

        // Assert
        actual.ShouldNotBeSameAs(original);
        actual.Name.ShouldBe(MutationName);
        actual.Type.ShouldBeSameAs(expected.Type);
        original.Type.ShouldBeSameAs(MutationKind.Transitional);
    }

    [Test]
    public void GivenNullSubjectThenArgumentNullExceptionIsThrown()
    {
        // Arrange
        Mutation? subject = default;

        // Act
        Func<Mutation> act = () => subject!.IsCreational();

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(nameof(subject));
    }
}