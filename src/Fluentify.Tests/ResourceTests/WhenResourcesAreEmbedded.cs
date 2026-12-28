namespace Fluentify.ResourceTests;

using System.Reflection;

public sealed class WhenResourcesAreEmbedded
{
    [Test]
    public void GivenEmbeddedResourcesThenEachFileIsNamedForItsOwningType()
    {
        // Arrange
        Assembly assembly = typeof(ClassGenerator).Assembly;
        var expectedNames = assembly
            .GetTypes()
            .Where(type => !type.IsNested)
            .Select(type => $"{type.Namespace}.{type.Name.Split('`')[0]}.Resources.resources")
            .ToHashSet(StringComparer.Ordinal);

        // Act
        string[] names = assembly
            .GetManifestResourceNames()
            .Where(name => name.EndsWith(".resources", StringComparison.Ordinal))
            .ToArray();

        // Assert
        names.ShouldNotBeEmpty();
        names
            .Except(expectedNames, StringComparer.Ordinal)
            .ShouldBeEmpty();
    }
}