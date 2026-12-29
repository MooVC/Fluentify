namespace Fluentify.IgnoredReturnValueAnalyzerTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Testing;

public sealed class WhenExecuted : AnalyzerTests<IgnoredReturnValueAnalyzer, ClassGenerator>
{
    private const string SettingsSource = """
        using Fluentify;

        [Fluentify]
        public sealed class Settings
        {
            public int Count { get; set; }

            [Shortcut("Enable", true)]
            public bool IsEnabled { get; set; }

            [Descriptor("Named")]
            public string Name { get; set; }
        }
        """;

    public WhenExecuted()
        : base(
            Records.ReferenceAssemblies,
            Records.LanguageVersion,
            typeof(FluentifyAttributeGenerator),
            typeof(DescriptorAttributeGenerator),
            typeof(ShortcutAttributeGenerator),
            typeof(InternalExtensionsGenerator),
            typeof(ClassGenerator),
            typeof(RecordGenerator))
    {
    }

    [Test]
    public async Task GivenAConfiguredShortcutThenOnlyTheIgnoredOuterUpdateIsReported()
    {
        // Arrange
        TestCode = SettingsSource + Environment.NewLine + """
            [Fluentify]
            public sealed class Service
            {
                [Shortcut("Enable", true, Configure = nameof(Settings))]
                public bool IsEnabled { get; set; }

                public Settings Settings { get; set; }
            }

            public static class Example
            {
                public static Service Update(Service service)
                {
                    service.{|#0:Enable|}(settings => settings.WithCount(1));
                    _ = service.Enable(settings => settings.WithCount(2));
                    return service.Enable(settings => settings.WithCount(3));
                }
            }
            """;
        ExpectWarning(0, "Enable");

        // Act & Assert
        await ActAndAssertAsync();
    }

    [Test]
    public async Task GivenIgnoredUpdatesThenOnlyTheFinalCallInEachChainIsReported()
    {
        // Arrange
        TestCode = SettingsSource + Environment.NewLine + """
            public static partial class SettingsExtensions
            {
                public static void Update(Settings settings)
                {
                    settings.{|#0:WithCount|}(1);
                    settings.WithCount(2).{|#1:Named|}("Example");
                    settings?.{|#2:WithCount|}(3);
                    settings?.WithCount(4)?.{|#3:Named|}("Example");
                    SettingsExtensions.{|#4:WithCount|}(settings, 5);
                    settings.{|#5:With|}(count: () => 6);
                    settings.{|#6:Enable|}();
                    {|#7:WithCount|}(settings, 7);
                }
            }
            """;
        ExpectWarning(0, "WithCount");
        ExpectWarning(1, "Named");
        ExpectWarning(2, "WithCount");
        ExpectWarning(3, "Named");
        ExpectWarning(4, "WithCount");
        ExpectWarning(5, "With");
        ExpectWarning(6, "Enable");
        ExpectWarning(7, "WithCount");

        // Act & Assert
        await ActAndAssertAsync();
    }

    [Test]
    public async Task GivenVoidExpressionBodiesAndLambdasThenIgnoredResultsAreReported()
    {
        // Arrange
        TestCode = """
            using System;
            using Fluentify;

            [Fluentify]
            public partial record Entry(int Count);

            public static class Example
            {
                public static void Update(Entry entry) => entry.{|#0:WithCount|}(1);

                public static Action<Entry> CreateHandler() => entry => entry.{|#1:WithCount|}(2);

                public static Func<Entry, Entry> CreateUpdate() => entry => entry.WithCount(3);

                public static Entry Change(Entry entry) => entry.WithCount(4);
            }
            """;
        ExpectWarning(0, "WithCount");
        ExpectWarning(1, "WithCount");

        // Act & Assert
        await ActAndAssertAsync();
    }

    [Test]
    public async Task GivenUsedOrExplicitlyDiscardedResultsThenNoDiagnosticIsRaised()
    {
        // Arrange
        TestCode = SettingsSource + Environment.NewLine + """
            public static class Example
            {
                public static Settings Update(Settings settings)
                {
                    _ = settings.WithCount(1);
                    _ = settings?.WithCount(2);
                    var renamed = settings.WithCount(3).Named("Example");
                    Consume(renamed.Enable());
                    renamed.WithCount(4).ToString();
                    settings = renamed.With(count: () => 5);
                    return settings.WithCount(6);
                }

                private static void Consume(Settings settings) { }
            }
            """;

        // Act & Assert
        await ActAndAssertAsync();
    }

    [Test]
    public async Task GivenUnrelatedMethodsAndASimilarlyNamedAttributeThenNoDiagnosticIsRaised()
    {
        // Arrange
        TestCode = SettingsSource + Environment.NewLine + """
            namespace Other
            {
                public sealed class FluentUpdateAttribute : System.Attribute { }

                public static class SettingsExtensions
                {
                    [FluentUpdate]
                    public static Settings WithCount(this Settings settings, string count) => settings;

                    public static Settings WithName(this Settings settings, string name) => settings;

                    public static void Update(Settings settings)
                    {
                        settings.WithCount("1");
                        settings.WithName("Example");
                        System.Linq.Enumerable.Count(new[] { settings });
                    }
                }
            }
            """;

        // Act & Assert
        await ActAndAssertAsync();
    }

    [Test]
    public async Task GivenAGeneratedUpdateFromAReferencedAssemblyThenTheIgnoredResultIsReported()
    {
        // Arrange
        TestState.AdditionalReferences.Add(await CreateLibraryAsync());
        TestCode = """
            using Library;

            public static class Example
            {
                public static void Update(Item item)
                {
                    item.{|#0:WithCount|}(1);
                    _ = item.WithCount(2);
                }
            }
            """;
        ExpectWarning(0, "WithCount");

        // Act & Assert
        await ActAndAssertAsync();
    }

    private async Task<MetadataReference> CreateLibraryAsync()
    {
        const string Source = """
            namespace Library
            {
                using Fluentify;

                [Fluentify]
                public sealed class Item
                {
                    public int Count { get; set; }
                }
            }
            """;

        ImmutableArray<MetadataReference> references = await ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        var library = CSharpCompilation.Create(
            "Library",
            [CSharpSyntaxTree.ParseText(Source)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            new FluentifyAttributeGenerator().AsSourceGenerator(),
            new InternalExtensionsGenerator().AsSourceGenerator(),
            new ClassGenerator().AsSourceGenerator());
        _ = driver.RunGeneratorsAndUpdateCompilation(library, out Compilation generated, out _);

        using var stream = new MemoryStream();
        EmitResult result = generated.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    private void ExpectWarning(int location, string method)
    {
        ExpectedDiagnostics.Add(new DiagnosticResult(IgnoredReturnValueAnalyzer.IgnoredReturnValueRule)
            .WithLocation(location)
            .WithArguments(method));
    }
}