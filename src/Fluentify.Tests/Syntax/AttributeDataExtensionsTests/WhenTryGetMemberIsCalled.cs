namespace Fluentify.Syntax.AttributeDataExtensionsTests;

using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using static Fluentify.Syntax.AttributeDataExtensions_Resources;

public sealed class WhenTryGetMemberIsCalled
{
    private const string AttributeSource = """
        namespace Fluentify
        {
            using System;

            internal sealed class AutoInitializeWithAttribute : Attribute
            {
                public AutoInitializeWithAttribute()
                {
                }

                public AutoInitializeWithAttribute(string factory)
                {
                }
            }
        }
        """;

    [Test]
    public void GivenNullAttributeThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => AttributeDataExtensions.TryGetMember(default!, out _);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("attribute");
        exception.Message.ShouldStartWith(TryGetMemberAttributeRequired);
    }

    [Test]
    public void GivenAttributeWithoutArgumentsThenFalseIsReturned()
    {
        // Arrange
        AttributeData attribute = GetAttributeFromSource("""
            using Fluentify;

            public sealed class Sample
            {
                [AutoInitializeWith]
                public int Value { get; }
            }
            """);

        // Act
        bool result = attribute.TryGetMember(out string member);

        // Assert
        result.ShouldBeFalse();
        member.ShouldBe(string.Empty);
    }

    [Test]
    public void GivenConstructorArgumentFromMetadataThenMemberIsReturned()
    {
        // Arrange
        AttributeData attribute = GetAttributeFromMetadata("""
            public sealed class Sample
            {
                [Fluentify.AutoInitializeWith("Build")]
                public int Value { get; }
            }
            """);

        // Act
        bool result = attribute.TryGetMember(out string member);

        // Assert
        result.ShouldBeTrue();
        member.ShouldBe("Build");
    }

    [Test]
    public void GivenNameofArgumentThenMemberIsReturned()
    {
        // Arrange
        AttributeData attribute = GetAttributeFromSource("""
            using Fluentify;

            public sealed class Sample
            {
                [AutoInitializeWith(nameof(Create))]
                public int Value { get; }

                public static void Create()
                {
                }
            }
            """);

        // Act
        bool result = attribute.TryGetMember(out string member);

        // Assert
        result.ShouldBeTrue();
        member.ShouldBe("nameof(Create)");
    }

    [Test]
    public void GivenStringLiteralArgumentThenMemberIsReturned()
    {
        // Arrange
        AttributeData attribute = GetAttributeFromSource("""
            using Fluentify;

            public sealed class Sample
            {
                [AutoInitializeWith("Create")]
                public int Value { get; }
            }
            """);

        // Act
        bool result = attribute.TryGetMember(out string member);

        // Assert
        result.ShouldBeTrue();
        member.ShouldBe("Create");
    }

    private static AttributeData GetAttributeFromSource(string source)
    {
        Compilation compilation = CreateCompilation($"{AttributeSource}\n\n{source}");
        INamedTypeSymbol type = compilation.GetTypeByMetadataName("Sample")!;
        IPropertySymbol property = type
            .GetMembers()
            .OfType<IPropertySymbol>()
            .Single();

        return property
            .GetAttributes()
            .Single();
    }

    private static AttributeData GetAttributeFromMetadata(string source)
    {
        Compilation compilation = CreateCompilation($"{AttributeSource}\n\n{source}");

        using var stream = new MemoryStream();
        EmitResult emitResult = compilation.Emit(stream);
        emitResult.Success.ShouldBeTrue();

        PortableExecutableReference reference = MetadataReference.CreateFromImage(stream.ToArray());

        var metadataCompilation = CSharpCompilation.Create(
            "Metadata",
            references: GetReferences()
                .Add(reference));

        INamedTypeSymbol type = metadataCompilation.GetTypeByMetadataName("Sample")!;
        IPropertySymbol property = type
            .GetMembers()
            .OfType<IPropertySymbol>()
            .Single();

        return property
            .GetAttributes()
            .Single();
    }

    private static Compilation CreateCompilation(string source)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);

        return CSharpCompilation.Create(
            "Fluentify.Tests",
            [tree],
            GetReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static ImmutableArray<MetadataReference> GetReferences()
    {
        return
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
        ];
    }
}