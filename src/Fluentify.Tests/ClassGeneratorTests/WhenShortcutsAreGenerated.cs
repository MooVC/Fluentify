namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("apply", "1", "int")]
    [Arguments("Apply_Default", "1", "int")]
    [Arguments("Not-Valid", "1", "int")]
    [Arguments("Apply", "\"wrong type\"", "int")]
    [Arguments("Apply", "256", "byte")]
    [Arguments("Apply", "new int[] { 1 }", "object")]
    [Arguments("Apply", "Mode.On", "object")]
    [Arguments("Apply", "null", "string")]
    [Arguments("Apply", "nameof(Defaults.Empty)", "string")]
    [Arguments("Apply", "nameof(Defaults.Text)", "Defaults")]
    [Arguments("Apply", "nameof(Defaults.Hidden)", "Defaults")]
    [Arguments("Apply", "nameof(Defaults.Instance)", "Defaults")]
    [Arguments("Apply", "nameof(string.Length)", "string")]
    [Arguments("Apply", "typeof(List<>), \"Count\"", "int")]
    [Arguments("Apply", "typeof(Defaults), \"Missing\"", "int")]
    [Arguments("Apply", "typeof(Defaults), \"Private\"", "int")]
    [Arguments("Apply", "typeof(Defaults), nameof(Defaults.Restricted)", "int")]
    [Arguments("Apply", "typeof(Defaults), nameof(Defaults.Instance)", "int")]
    [Arguments("Apply", "typeof(Defaults), nameof(Defaults.Text)", "int")]
    [Arguments("Apply", "typeof(Defaults), nameof(Defaults.Array)", "int[]")]
    [Arguments("Apply", "typeof(Defaults), nameof(Defaults.Items)", "List<int>")]
    public async Task GivenAnInvalidShortcutThenOnlyThatShortcutIsReportedAndOmitted(string name, string arguments, string propertyType)
    {
        // Arrange
        string attribute = $"Shortcut(\"{name}\", {arguments})";
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            public sealed class Defaults
            {
                private static int Private => 1;
                public static int Restricted { private get; set; }
                public static string Empty => "external";
                public static Defaults Hidden { private get; set; }
                public int Instance => 2;
                public static string Text => "text";
                public static int[] Array => new int[0];
                public static List<int> Items => new List<int>();
            }

            [Fluentify]
            public sealed class Settings
            {
                private enum Mode { On }

                [{{attribute}}]
                public {{propertyType}} Value { get; set; }

                [Shortcut("Reset", 0)]
                public int Count { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY18", source, attribute);
        extensions
            .GetMembers(name)
            .ShouldBeEmpty();
        extensions
            .GetMembers("Reset")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("nameof(Choice.Creational)", "global::Settings.Kinds.Creational")]
    [Arguments("nameof(Choice.@default)", "global::Settings.Kinds.@default")]
    [Arguments("typeof(Defaults), nameof(Defaults.Creational)", "global::Defaults.Creational")]
    public async Task GivenANamedMemberThenTheShortcutReadsTheCorrectProviderDirectly(string arguments, string expected)
    {
        // Arrange
        string source = $$"""
            using Fluentify;
            using Choice = Settings.Kinds;

            public static class Defaults
            {
                public static Choice Creational => Choice.@default;
            }

            [Fluentify]
            public sealed class Settings
            {
                public sealed class Kinds
                {
                    public static readonly Kinds Creational = new Kinds();
                    public static Kinds @default => new Kinds();
                }

                [Shortcut("Apply", {{arguments}})]
                public Kinds Type { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        ISymbol method = extensions
            .GetMembers("Apply")
            .ShouldHaveSingleItem();
        string declaration = (await method.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain($"return WithType(subject, value: {expected});");
    }

    [Test]
    public async Task GivenReorderedArgumentsThenNameofResolvesOnTheUnderlyingNullableType()
    {
        // Arrange
        const string Source = """
            using System;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut(value: (nameof(DayOfWeek.Friday)), name: "OnFriday")]
                public DayOfWeek? Day { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        ISymbol method = extensions
            .GetMembers("OnFriday")
            .ShouldHaveSingleItem();
        string declaration = (await method.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain("global::System.DayOfWeek.Friday");
    }

    [Test]
    public async Task GivenANullableProviderThenTheOrdinarySetterGuardsTheValueWithoutNullableWarnings()
    {
        // Arrange
        const string Source = """
            #nullable enable
            using Fluentify;

            public static class Defaults
            {
                public static string? Missing => null;
            }

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("Reset", typeof(Defaults), nameof(Defaults.Missing))]
                public string Text { get; set; } = string.Empty;
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, language: LanguageVersion.CSharp9);

        // Assert
        diagnostics.ShouldBeEmpty();
        ISymbol method = extensions
            .GetMembers("Reset")
            .ShouldHaveSingleItem();
        string declaration = (await method.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain("return WithText(subject, value: global::Defaults.Missing!);");
    }

    [Test]
    public async Task GivenAStringConstantContainingAMemberNameThenTheShortcutKeepsTheLiteral()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                private const string Label = nameof(string.Empty);

                [Shortcut("SetLabel", Label)]
                public string Text { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        ISymbol method = extensions
            .GetMembers("SetLabel")
            .ShouldHaveSingleItem();
        string declaration = (await method.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain("\"Empty\"");
    }

    [Test]
    public async Task GivenANestedGenericTypeThenItsShortcutsPreserveConstraintsAndReferenceStaticMembersDirectly()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public static class Outer
            {
                public static class Values
                {
                    public static readonly int First = 1;
                    public static int @default => 2;
                }

                [Fluentify]
                public sealed class Settings<T> where T : class
                {
                    [Shortcut("First", typeof(Values), nameof(Values.First))]
                    [Shortcut("Reset", typeof(Values), nameof(Values.@default))]
                    public int Count { get; set; }

                    public T Item { get; set; }
                }

                public static Settings<string> Update(Settings<string> settings) => settings.First().Reset();
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source, "OuterSettingsExtensions");

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol first = extensions
            .GetMembers("First")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        first.TypeParameters
            .ShouldHaveSingleItem()
            .HasReferenceTypeConstraint
            .ShouldBeTrue();
        string declaration = (await first.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain("global::Outer.Values.First");
    }

    [Test]
    [Arguments("char", "'a'")]
    [Arguments("string", "\"\\\"quoted\\\"\"")]
    [Arguments("float", "1.25f")]
    [Arguments("float", "float.NaN")]
    [Arguments("float", "float.PositiveInfinity")]
    [Arguments("float", "float.NegativeInfinity")]
    [Arguments("double", "1.25d")]
    [Arguments("double", "double.NaN")]
    [Arguments("double", "double.PositiveInfinity")]
    [Arguments("double", "double.NegativeInfinity")]
    public async Task GivenATypedConstantThenACompilableShortcutIsGenerated(string type, string value)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("Reset", {{value}})]
                public {{type}} Value { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Reset")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("With")]
    [Arguments("SettingsExtensions")]
    [Arguments("ToString")]
    [Arguments("Reset")]
    [Arguments("Restore")]
    [Arguments("BeforeReset")]
    [Arguments("AfterReset")]
    [Arguments("WithTags")]
    public async Task GivenAConflictingMemberThenTheShortcutIsReportedAndOmitted(string name)
    {
        // Arrange
        string attribute = $"Shortcut(\"{name}\", 1)";
        string source = $$"""
            using Fluentify;

            public class Base
            {
                public void Reset(bool force = false) { }
            }

            [Fluentify]
            public sealed class Settings : Base
            {
                [{{attribute}}]
                public int Value { get; set; }

                public System.Action BeforeReset { get; set; }
                public System.Action AfterReset;
                public string[] Tags { get; set; }

                public void Restore(params int[] values) { }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, attribute);
        extensions
            .GetMembers(name)
            .OfType<IMethodSymbol>()
            .Where(method => method.Parameters.Length == 1)
            .ShouldBeEmpty();
        extensions
            .GetMembers("WithTags")
            .OfType<IMethodSymbol>()
            .ShouldContain(method => method.Parameters.Length == 2 && method.Parameters[1].IsParams);
    }

    [Test]
    [Arguments("TOuter")]
    [Arguments("TInner")]
    public async Task GivenATypeParameterNameThenTheShortcutIsReportedAndOmitted(string name)
    {
        // Arrange
        string attribute = $"Shortcut(\"{name}\", 1)";
        string source = $$"""
            using Fluentify;

            public sealed class Outer<TOuter>
            {
                [Fluentify]
                public sealed class Settings<TInner>
                {
                    [{{attribute}}]
                    public int Count { get; set; }
                }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source, "OuterSettingsExtensions");

        // Assert
        AssertError(diagnostics, "FLTFY19", source, attribute);
        extensions
            .GetMembers(name)
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAShortcutNamedAfterABooleanSetterThenBothOverloadsAreCallable()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("IsEnabled", true)]
                public bool IsEnabled { get; set; }

                public static Settings Update(Settings settings) => settings.IsEnabled().IsEnabled(false);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("IsEnabled")
            .OfType<IMethodSymbol>()
            .ShouldContain(method => method.Parameters.Length == 1);
    }

    [Test]
    public async Task GivenAnUnrelatedGlobalShortcutAttributeThenOnlyTheFluentifyShortcutIsGenerated()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public sealed class Shortcut : System.Attribute
            {
                public Shortcut(string name, object value) { }
            }

            [Fluentify]
            public sealed class Settings
            {
                [global::Shortcut("Foreign", 1)]
                [global::Fluentify.Shortcut("Reset", 0)]
                public int Count { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Foreign")
            .ShouldBeEmpty();
        extensions
            .GetMembers("Reset")
            .ShouldHaveSingleItem();
    }

    [Test]
    public async Task GivenAReadOnlyPropertyThenTheShortcutIsReportedAndOmitted()
    {
        // Arrange
        const string Attribute = "Shortcut(\"Reset\", 0)";
        const string Source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{Attribute}}]
                public int Count => 1;

                public int Other { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        AssertError(diagnostics, "FLTFY18", Source, Attribute);
        extensions
            .GetMembers("Reset")
            .ShouldBeEmpty();
    }

    [Test]
    public async Task GivenAConstantThatFitsThenTheShortcutAcceptsAnImplicitConstantConversion()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("Reset", 0)]
                [Shortcut(value: 255, name: "Maximize")]
                public byte Count { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Reset")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("Maximize")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenDuplicateNamesThenOnlyTheSecondShortcutIsReportedAndOmitted(bool sameProperty)
    {
        // Arrange
        const string Duplicate = "Shortcut(\"Reset\", 2)";
        string firstProperty = sameProperty ? string.Empty : "public int First { get; set; }";
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Shortcut("Reset", 1)]
                {{firstProperty}}
                [{{Duplicate}}]
                public int Second { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, "FLTFY19", source, Duplicate);
        ISymbol shortcut = extensions
            .GetMembers("Reset")
            .ShouldHaveSingleItem();
        string declaration = (await shortcut.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain(sameProperty ? "WithSecond(" : "WithFirst(");
    }

    [Test]
    public async Task GivenAnIgnoredPropertyThenItsShortcutsAreSkippedWithoutDiagnosticsOrNameConflicts()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Ignore]
                [Shortcut("Ignored", 1)]
                [Shortcut("invalid", null)]
                [Shortcut("Reset", 2)]
                public int Value { get; set; }

                [Shortcut("Reset", 0)]
                public int Count { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("Ignored")
            .ShouldBeEmpty();
        extensions
            .GetMembers("invalid")
            .ShouldBeEmpty();
        extensions
            .GetMembers("Reset")
            .ShouldHaveSingleItem();
    }

    private static void AssertError(ImmutableArray<Diagnostic> diagnostics, string id, string source, string attribute)
    {
        Diagnostic diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe(id);
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
        diagnostic.Descriptor.Title
            .ToString()
            .ShouldNotBeEmpty();
        diagnostic
            .GetMessage()
            .ShouldNotBeEmpty();
        diagnostic.Location.IsInSource.ShouldBeTrue();
        diagnostic.Location.SourceSpan.ShouldBe(new TextSpan(source.IndexOf(attribute, StringComparison.Ordinal), attribute.Length));
    }

    private static async Task<(ImmutableArray<Diagnostic> Diagnostics, INamedTypeSymbol Extensions)> GenerateAsync(
        string source,
        string extensionType = "SettingsExtensions",
        LanguageVersion? language = default,
        MetadataReference? dependency = default)
    {
        ImmutableArray<MetadataReference> references = await Classes.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        var options = new CSharpParseOptions(language ?? Classes.LanguageVersion);
        var compilation = CSharpCompilation.Create(
            "Shortcuts",
            [CSharpSyntaxTree.ParseText(source, options)],
            dependency is null ? references : references.Add(dependency),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [
                new AutoInitializeWithAttributeGenerator().AsSourceGenerator(),
                new DescriptorAttributeGenerator().AsSourceGenerator(),
                new FluentifyAttributeGenerator().AsSourceGenerator(),
                new HideAttributeGenerator().AsSourceGenerator(),
                new IgnoreAttributeGenerator().AsSourceGenerator(),
                new ShortcutAttributeGenerator().AsSourceGenerator(),
                new SkipAutoInitializationAttributeGenerator().AsSourceGenerator(),
                new InternalExtensionsGenerator().AsSourceGenerator(),
                new ClassGenerator().AsSourceGenerator(),
            ],
            parseOptions: options);

        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation generated, out ImmutableArray<Diagnostic> diagnostics);
        generated
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error || diagnostic.Id == "CS8604")
            .ShouldBeEmpty();
        INamedTypeSymbol extensions = generated.GlobalNamespace
            .GetTypeMembers(extensionType)
            .ShouldHaveSingleItem();

        return (diagnostics, extensions);
    }
}