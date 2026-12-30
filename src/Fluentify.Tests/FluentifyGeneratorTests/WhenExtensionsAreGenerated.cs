namespace Fluentify.FluentifyGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class WhenExtensionsAreGenerated
{
    [Test]
    [Arguments("class", true)]
    [Arguments("class", false)]
    [Arguments("record", true)]
    [Arguments("record", false)]
    public async Task GivenAttributesOnSeparatePartialDeclarationsThenOnlyOneSetOfExtensionsIsGenerated(string kind, bool sameFile)
    {
        // Arrange
        string first = $$"""
            [System.Serializable]
            public sealed partial {{kind}} Settings
            {
                public string Name { get; set; }
            }
            """;
        string second = $$"""
            [Fluentify.Fluentify]
            public sealed partial {{kind}} Settings
            {
                public int Age { get; set; }

                public Settings Update() => this
                    .WithName("Jane")
                    .WithAge(25);
            }
            """;
        string[] sources = sameFile ? [first + Environment.NewLine + second] : [first, second];

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(sources);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithName")
            .ShouldNotBeEmpty();
        extensions
            .GetMembers("WithAge")
            .ShouldNotBeEmpty();
    }

    [Test]
    [Arguments("class")]
    [Arguments("record")]
    public async Task GivenAReadOnlyPropertyHidingAWritableBasePropertyThenOnlyVisibleSettersAreGenerated(string kind)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            public {{kind}} Person
            {
                [Descriptor("Named")]
                public string Name { get; set; }

                public int Age { get; set; }
            }

            [Fluentify]
            public sealed {{kind}} Settings : Person
            {
                public new string Name => base.Name;

                public bool Enabled { get; set; }

                public Settings Update() => this
                    .WithAge(25)
                    .Enabled(true);
            }
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Named")
            .ShouldBeEmpty();
        extensions
            .GetMembers("WithName")
            .ShouldBeEmpty();
    }

    [Test]
    [Arguments("private")]
    [Arguments("protected")]
    [Arguments("private protected")]
    public async Task GivenAnInaccessibleShadowThenTheAccessibleBaseSetterIsStillGenerated(string visibility)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            public class Person
            {
                public string Name { get; set; }
            }

            [Fluentify]
            public class Settings : Person
            {
                {{visibility}} new string Name => base.Name;

                public Settings Update() => this.WithName("Jane");
            }
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithName")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("Name", "public class Name<T> { }")]
    [Arguments("get_Other", "public string Other { get; set; }")]
    [Arguments("set_Other", "public string Other { get; set; }")]
    public async Task GivenANestedGenericTypeOrAnAccessorThenTheInheritedSetterRemainsAvailable(string property, string member)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            public class Person
            {
                [Descriptor("Named")]
                public string {{property}} { get; set; }
            }

            [Fluentify]
            public class Settings : Person
            {
                {{member}}

                public Settings Update() => this.Named("Jane");
            }
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Named")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("public new string Name() => base.Name;")]
    [Arguments("public new string Name<T>() => base.Name;")]
    [Arguments("public new class Name { }")]
    [Arguments("public new string Name;")]
    [Arguments("internal new string Name => base.Name;")]
    public async Task GivenAnAccessibleMemberHidingAPropertyThenNoBaseSetterIsGenerated(string member)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            public class Person
            {
                public string Name { get; set; }
            }

            [Fluentify]
            public class Settings : Person
            {
                {{member}}

                public int Age { get; set; }

                public Settings Update() => this.WithAge(21);
            }
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithName")
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAnInaccessibleElementMemberThenTheCollectionShortcutCanUseTheBaseProperty()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public class Person
            {
                public string Name { get; set; }
            }

            [Fluentify]
            public class Guest : Person
            {
                private new string Name => base.Name;
            }

            [Fluentify]
            public class Settings
            {
                [Shortcut("AddGuest", Parameters = new[] { nameof(Person.Name) })]
                public Guest[] Guests { get; set; }

                public Settings Update() => this.AddGuest("Jane");
            }
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("AddGuest")
            .ShouldHaveSingleItem();
    }

    [Test]
    public async Task GivenAnInaccessiblePropertyThenItsShortcutIsStillDiagnosed()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public class Settings
            {
                [Shortcut("Enable", true)]
                private bool Enabled { get; set; }

                public int Age { get; set; }
            }
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(Source);

        // Assert
        diagnostics
            .ShouldHaveSingleItem()
            .Id.ShouldBe("FLTFY18");
        extensions
            .GetMembers("Enable")
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAnInheritedParameterDisallowingNullThenTheSetterGuardsAndTheClearingShortcutIsRejected()
    {
        // Arrange
        const string Source = """
            #nullable enable
            using Fluentify;
            using System.Diagnostics.CodeAnalysis;

            public record Person(string? Name);

            [Fluentify]
            public sealed partial record Settings([DisallowNull, Shortcut("WithoutName")] string? Name) : Person(Name);
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(Source);

        // Assert
        diagnostics
            .ShouldHaveSingleItem()
            .Id.ShouldBe("FLTFY18");
        extensions
            .GetMembers("WithoutName")
            .ShouldBeEmpty();
        IMethodSymbol setter = extensions
            .GetMembers("WithName")
            .OfType<IMethodSymbol>()
            .Single(method => method.Parameters[1].Type.SpecialType == SpecialType.System_String);
        SyntaxNode declaration = await setter.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync();
        declaration
            .ToString()
            .ShouldContain("ThrowIfNull(value, \"value\")");
    }

    [Test]
    [Arguments("AllowNull")]
    [Arguments("MaybeNull")]
    public async Task GivenAnInheritedParameterAcceptingNullThenTheClearingShortcutIsGenerated(string attribute)
    {
        // Arrange
        string source = $$"""
            #nullable enable
            using Fluentify;
            using System.Diagnostics.CodeAnalysis;

            public record Person(string Name);

            [Fluentify]
            public sealed partial record Settings([{{attribute}}, Shortcut("WithoutName")] string Name) : Person(Name)
            {
                public Settings Clear() => this.WithoutName();
            }
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithoutName")
            .ShouldHaveSingleItem();
    }

    [Test]
    public async Task GivenAnInheritedCollectionSkippingInitializationThenItsElementShortcutIsRejected()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Line
            {
                public string Name { get; set; }
            }

            public record Order(Line[] Items);

            [Fluentify]
            public sealed partial record Settings(
                [SkipAutoInitialization, Shortcut("AddItem", Parameters = new[] { nameof(Line.Name) })] Line[] Items) : Order(Items);
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(Source);

        // Assert
        diagnostics
            .ShouldHaveSingleItem()
            .Id.ShouldBe("FLTFY18");
        extensions
            .GetMembers("AddItem")
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAnInheritedConfigurationTargetSkippingInitializationThenItsBuilderShortcutIsRejected()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public sealed class Options { }

            public record Configuration(Options Details);

            [Fluentify]
            public sealed partial record Settings(
                [SkipAutoInitialization] Options Details,
                [Shortcut("Enable", true, Configure = nameof(Settings.Details))] bool Enabled) : Configuration(Details);
            """;

        // Act
        (INamedTypeSymbol extensions, ImmutableArray<Diagnostic> diagnostics) = await GenerateAsync(Source);

        // Assert
        diagnostics
            .ShouldHaveSingleItem()
            .Id.ShouldBe("FLTFY18");
        extensions
            .GetMembers("Enable")
            .ShouldBeEmpty();
    }

    private static async Task<(INamedTypeSymbol Extensions, ImmutableArray<Diagnostic> Diagnostics)> GenerateAsync(params string[] sources)
    {
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        var options = new CSharpParseOptions(Records.LanguageVersion);
        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            sources.Select(source => CSharpSyntaxTree.ParseText(source, options)),
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [
                new DescriptorAttributeGenerator().AsSourceGenerator(),
                new FluentifyAttributeGenerator().AsSourceGenerator(),
                new InternalExtensionsGenerator().AsSourceGenerator(),
                new ShortcutAttributeGenerator().AsSourceGenerator(),
                new SkipAutoInitializationAttributeGenerator().AsSourceGenerator(),
                new ClassGenerator().AsSourceGenerator(),
                new RecordGenerator().AsSourceGenerator(),
            ],
            parseOptions: options);

        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation generated, out ImmutableArray<Diagnostic> diagnostics);
        generated
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();
        INamedTypeSymbol extensions = generated.GlobalNamespace
            .GetTypeMembers("SettingsExtensions")
            .ShouldHaveSingleItem();

        return (extensions, diagnostics);
    }
}