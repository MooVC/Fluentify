namespace Fluentify.RecordGeneratorTests;

using System.Collections.Immutable;
using System.Reflection;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CSharp.RuntimeBinder;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("(int data)", "custom", "next")]
    [Arguments("(string data)", "42", "custom")]
    [Arguments("(string data, int index = 0)", "42", "custom")]
    [Arguments("(params int[] data)", "custom", "next")]
    [Arguments("<T>(params T[] data) where T : struct", "custom", "next")]
    [Arguments("(in int data)", "custom", "next")]
    [Arguments("<T>(T data) where T : struct", "custom", "next")]
    [Arguments("<T>(int data)", "42", "next")]
    [Arguments("(System.Func<int, int> data)", "42", "next")]
    [Arguments("(System.ReadOnlySpan<byte> data)", "42", "next")]
    [Arguments("(long data)", "custom", "next")]
    public async Task GivenDynamicBuildersThenOnlyCompatibleValuesReachTheCustomSetter(
        string signature,
        string integerResult,
        string stringResult)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed partial record Note([Descriptor("Change")] dynamic Data)
            {
                public Note Change{{signature}} => new Note("custom");

                public static string Run()
                {
                    var original = new Note("initial");
                    return string.Join(",", new object[]
                    {
                        original.Change((dynamic value) => 42).Data,
                        original.Change((dynamic value) => "next").Data,
                        original.Change("seed", value => 42).Data,
                        original.Change("seed", value => "next").Data,
                        original.Data,
                    });
                }
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation generated = Generate("DynamicSetters", source, references);
        string expected = $"{integerResult},{stringResult},{integerResult},{stringResult},initial";

        // Act
        string actual = RunDynamicBuilder(generated);

        // Assert
        actual.ShouldBe(expected);
    }

    [Test]
    public async Task GivenAThrowingSetterThenDynamicDispatchPropagatesItsException()
    {
        // Arrange
        const string Source = """
            using Fluentify;
            using Microsoft.CSharp.RuntimeBinder;

            [Fluentify]
            public sealed partial record Note(dynamic Data)
            {
                public Note WithData(int data) => throw new RuntimeBinderException("custom");

                public static string Run() => (string)new Note("initial").WithData(value => 42).Data;
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation generated = Generate("ThrowingDynamicSetter", Source, references);

        // Act
        Action act = () => RunDynamicBuilder(generated);

        // Assert
        RuntimeBinderException exception = act.ShouldThrow<RuntimeBinderException>();
        exception.Message.ShouldBe("custom");
    }

    [Test]
    public async Task GivenAShadowedDynamicTypeThenTheObjectSetterStillReceivesTheBuilderResult()
    {
        // Arrange
        const string Source = """
            using Fluentify;

            public record Base(dynamic Data);

            [Fluentify]
            public sealed partial record Settings<@dynamic>(@dynamic Value) : Base("initial")
            {
                public Settings<@dynamic> WithData(object data) => this with { Data = "custom" };
            }

            public static class Note
            {
                public static string Run() => (string)new Settings<int>(1).WithData(value => "next").Data;
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation generated = Generate("ShadowedDynamicSetter", Source, references);

        // Act
        string actual = RunDynamicBuilder(generated);

        // Assert
        actual.ShouldBe("custom");
    }

    [Test]
    [Arguments("Note<@dynamic>(@dynamic Value)", "Note<int>", "")]
    [Arguments("Note(int Value)", "Note", "public class @dynamic { }")]
    public async Task GivenAShadowedDynamicTypeThenTheInheritedRecordBuildersAcceptObject(string declaration, string closedType, string shadow)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            public record Base(dynamic Data);

            namespace Consumer
            {
                {{shadow}}

                [Fluentify]
                public sealed partial record {{declaration}} : Base("initial");

                public static class Caller
                {
                    public static {{closedType}} Update({{closedType}} note) => note
                        .WithData("item", value => value)
                        .WithData(value => value);
                }
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation generated = Generate("DynamicShadow", source, references);

        // Assert
        INamedTypeSymbol extensions = generated.GetTypeByMetadataName("Consumer.NoteExtensions").ShouldNotBeNull();
        extensions
            .GetMembers("WithData")
            .OfType<IMethodSymbol>()
            .Select(method => method.Parameters[^1].Type)
            .OfType<INamedTypeSymbol>()
            .Count(builder => builder.TypeKind == TypeKind.Delegate && builder.TypeArguments.All(argument => argument.SpecialType == SpecialType.System_Object))
            .ShouldBe(2);
    }

    [Test]
    [Arguments("WithData", "string data", OperationKind.DynamicInvocation)]
    [Arguments("Change", "string data, int index = 0", OperationKind.DynamicInvocation)]
    [Arguments("Change", "string data, int index", OperationKind.Invocation)]
    [Arguments("WithData", "object data, bool enabled", OperationKind.Invocation)]
    public async Task GivenAnInstanceSetterThenOnlyApplicableOverloadsUseDynamicDispatch(string name, string parameters, OperationKind expected)
    {
        // Arrange
        string additionalOverload = expected == OperationKind.DynamicInvocation
            ? $"public Note {name}(object data) => this;"
            : string.Empty;
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed partial record Note([Descriptor("{{name}}")] dynamic Data)
            {
                public Note {{name}}({{parameters}}) => this;

                {{additionalOverload}}
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation generated = Generate("DynamicOverloads", source, references);

        // Assert
        IMethodSymbol[] builders = generated.GlobalNamespace
            .GetTypeMembers("NoteExtensions")
            .ShouldHaveSingleItem()
            .GetMembers(name)
            .OfType<IMethodSymbol>()
            .Where(method => method.Parameters[^1].Type.TypeKind == TypeKind.Delegate)
            .ToArray();
        builders.Length.ShouldBe(2);
        foreach (IMethodSymbol builder in builders)
        {
            SyntaxNode method = await builder.DeclaringSyntaxReferences
                .Single()
                .GetSyntaxAsync();
            ReturnStatementSyntax result = method
                .DescendantNodes()
                .OfType<ReturnStatementSyntax>()
                .Single();
            SemanticModel model = generated.GetSemanticModel(method.SyntaxTree);
            model
                .GetOperation(result.Expression!)
                .ShouldNotBeNull()
                .Kind.ShouldBe(expected);
        }
    }

    private static string RunDynamicBuilder(Compilation compilation)
    {
        using var buffer = new MemoryStream();
        EmitResult result = compilation.Emit(buffer);
        result.Diagnostics
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();
        Func<string> run = Assembly
            .Load(buffer.ToArray())
            .GetType("Note")!
            .GetMethod("Run")!
            .CreateDelegate<Func<string>>();

        return run();
    }
}