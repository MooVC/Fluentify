namespace Fluentify.RecordGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

public sealed partial class WhenShortcutsAreGenerated
{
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
}