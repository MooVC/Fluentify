namespace Fluentify.Console.Class.FeatureTests;

public sealed class WhenIsMutationalIsCalled
{
    [Test]
    public void GivenAnExistingMutationThenTheShortcutUpdatesBothPropertiesOnACopy()
    {
        // Arrange
        const string MutationName = "Register";
        var original = new Feature
        {
            Mutation = new Mutation { Name = MutationName },
        };

        // Act
        Feature actual = original.IsMutational(mutation => mutation.IsCreational());

        // Assert
        actual.ShouldNotBeSameAs(original);
        actual.Type.ShouldBe(FeatureKind.Mutational);
        actual.Mutation.ShouldNotBeSameAs(original.Mutation);
        actual.Mutation.Name.ShouldBe(MutationName);
        actual.Mutation.Type.ShouldBeSameAs(MutationKind.Creational);
        original.Type.ShouldBe(FeatureKind.NonMutational);
        original.Mutation.Type.ShouldBeSameAs(MutationKind.Transitional);
    }

    [Test]
    public void GivenHiddenDescriptorsThenOnlyTheShortcutIsPublic()
    {
        // Arrange
        Func<Feature, Func<Mutation, Mutation>, Feature> configure = FeatureExtensions.IsMutational;
        Func<Feature, Func<Mutation, Mutation>, Feature> change = FeatureExtensions.Changes;
        Func<Feature, FeatureKind, Feature> setType = FeatureExtensions.OfType;

        // Act
        Feature actual = configure(new Feature(), mutation => mutation.IsCreational());

        // Assert
        actual.Type.ShouldBe(FeatureKind.Mutational);
        configure.Method.IsPublic.ShouldBeTrue();
        change.Method.IsAssembly.ShouldBeTrue();
        setType.Method.IsAssembly.ShouldBeTrue();
    }

    [Test]
    public void GivenNoExistingMutationThenTheBuilderReceivesANewInstance()
    {
        // Arrange
        var original = new Feature { Mutation = default! };

        // Act
        Feature actual = original.IsMutational(mutation => mutation.IsCreational());

        // Assert
        actual.Mutation.Type.ShouldBeSameAs(MutationKind.Creational);
        original.Mutation.ShouldBeNull();
    }

    [Test]
    [Arguments("subject")]
    [Arguments("builder")]
    public void GivenAMissingArgumentThenTheGuardIdentifiesTheArgument(string missing)
    {
        // Arrange
        Feature subject = missing == nameof(subject) ? default! : new Feature();
        Func<Mutation, Mutation> builder = missing == nameof(builder) ? default! : mutation => mutation.IsCreational();

        // Act
        Func<Feature> act = () => subject.IsMutational(builder);

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe(missing);
    }

    [Test]
    public void GivenABuilderReturningNullThenTheMutationGuardStillApplies()
    {
        // Arrange
        var original = new Feature();

        // Act
        Func<Feature> act = () => original.IsMutational(_ => default!);

        // Assert
        act
            .ShouldThrow<ArgumentNullException>()
            .ParamName
            .ShouldBe("value");
    }
}