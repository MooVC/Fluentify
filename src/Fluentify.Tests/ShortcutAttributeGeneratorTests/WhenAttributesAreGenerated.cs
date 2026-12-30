namespace Fluentify.ShortcutAttributeGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class WhenAttributesAreGenerated
{
    private const string Marker = "Fluentify.Internal.NamedValueAttribute";
    private const string Shortcut = "Fluentify.ShortcutAttribute";

    [Test]
    [Arguments(Shortcut, AttributeTargets.Parameter | AttributeTargets.Property, true)]
    [Arguments(Marker, AttributeTargets.Method, false)]
    public async Task GivenAnAttributeThenItsVisibilityAndUsageArePreserved(string name, AttributeTargets targets, bool allowMultiple)
    {
        // Arrange
        Compilation compilation = await GenerateAsync();

        // Act
        INamedTypeSymbol attribute = compilation.GetTypeByMetadataName(name)!;

        // Assert
        attribute.DeclaredAccessibility.ShouldBe(Accessibility.Internal);
        attribute.IsSealed.ShouldBeTrue();
        attribute.BaseType!
            .ToDisplayString()
            .ShouldBe("System.Attribute");
        AttributeData usage = attribute
            .GetAttributes()
            .Single(candidate => candidate.AttributeClass?.ToDisplayString() == "System.AttributeUsageAttribute");
        usage.ConstructorArguments[0].Value.ShouldBe((int)targets);
        usage.NamedArguments
            .Single(argument => argument.Key == nameof(AttributeUsageAttribute.Inherited))
            .Value.Value.ShouldBe(false);
        usage.NamedArguments
            .Any(argument => argument.Key == nameof(AttributeUsageAttribute.AllowMultiple) && argument.Value.Value is true)
            .ShouldBe(allowMultiple);
    }

    [Test]
    public async Task GivenCSharp73ThenAllThreeConstructorsAcceptNamedArguments()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public sealed class Type { }

            public sealed class Schedule
            {
                [Shortcut(name: "Add", Parameters = new[] { nameof(Start) })]
                public Schedule[] Events { get; set; }

                [Shortcut(name: "Today", declaringType: typeof(System.DateTime), memberName: nameof(System.DateTime.Today))]
                public System.DateTime Start { get; set; }

                [Fluentify.Internal.NamedValue]
                public void Update([Shortcut(name: "Enable", value: true, Configure = "Details")] bool enabled) { }
            }
            """;

        // Act
        Compilation compilation = await GenerateAsync(Source);

        // Assert
        INamedTypeSymbol attribute = compilation.GetTypeByMetadataName(Shortcut)!;
        attribute.InstanceConstructors.Length.ShouldBe(3);
        attribute.InstanceConstructors.ShouldAllBe(constructor => constructor.DeclaredAccessibility == Accessibility.Public);
    }

    [Test]
    [Arguments("Configure", "string", true)]
    [Arguments("DeclaringType", "System.Type", false)]
    [Arguments("MemberName", "string", false)]
    [Arguments("Name", "string", false)]
    [Arguments("Parameters", "string[]", true)]
    [Arguments("Value", "object", false)]
    public async Task GivenAShortcutPropertyThenItsTypeAndAccessorsArePreserved(string name, string type, bool writable)
    {
        // Arrange
        Compilation compilation = await GenerateAsync();
        INamedTypeSymbol attribute = compilation.GetTypeByMetadataName(Shortcut)!;

        // Act
        IPropertySymbol property = attribute
            .GetMembers(name)
            .OfType<IPropertySymbol>()
            .ShouldHaveSingleItem();

        // Assert
        property.Type
            .ToDisplayString()
            .ShouldBe(type);
        property.GetMethod!.DeclaredAccessibility.ShouldBe(Accessibility.Public);
        Accessibility? setter = property.SetMethod?.DeclaredAccessibility;
        setter.ShouldBe(writable ? Accessibility.Public : default(Accessibility?));
    }

    private static async Task<Compilation> GenerateAsync(string source = "")
    {
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        var options = new CSharpParseOptions(LanguageVersion.CSharp7_3);
        var compilation = CSharpCompilation.Create(
            "ShortcutAttributes",
            [CSharpSyntaxTree.ParseText(source, options)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new ShortcutAttributeGenerator().AsSourceGenerator()],
            parseOptions: options);

        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation generated, out ImmutableArray<Diagnostic> diagnostics);
        diagnostics.ShouldBeEmpty();
        generated
            .GetDiagnostics()
            .ShouldBeEmpty();

        return generated;
    }
}