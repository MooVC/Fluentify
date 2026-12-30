namespace Fluentify.RecordGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

public sealed partial class WhenShortcutsAreGenerated
{
    private const string InheritedConsumer = """
        using Fluentify;

        [Fluentify]
        public sealed partial record User(string Name) : Person(Name)
        {
            public User Update() => this.WithName("Jane");
        }
        """;

    [Test]
    [Arguments("int", "long")]
    [Arguments("long", "int")]
    public async Task GivenIndistinguishableConstructorNamesThenTheExactPositionalSignatureIsInherited(string primary, string secondary)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person([Descriptor("Named")] string Name, {{primary}} Code = default)
            {
                private {{primary}} Code { get; init; } = Code;

                public Person([Ignore] string Name, {{secondary}} Code) : this(Name, ({{primary}})Code) { }

                public void Deconstruct(out string name, out {{primary}} code) => (name, code) = (Name, Code);

                public void Deconstruct(out string name, out {{secondary}} code) => (name, code) = (Name, ({{secondary}})Code);
            }
            """;

        // Act & Assert
        await AssertInheritedNameDescriptorAsync(library);
    }

    [Test]
    [Arguments("(int X, int Y)", "(int, int)")]
    [Arguments("(int X, int Y)", "(int A, int B)")]
    [Arguments("(int X, int Y)", "System.ValueTuple<int, int>")]
    [Arguments("(int X, int Y)[]", "(int, int)[]")]
    [Arguments("object", "dynamic")]
    [Arguments("dynamic", "object")]
    public async Task GivenEquivalentDeconstructionTypesThenTheExportedSignatureIdentifiesThePositionalDescriptor(string input, string output)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person([Descriptor("Named")] string Name, {{input}} Info = default)
            {
                public void Deconstruct(out string name, out {{output}} info)
                {
                    name = Name;
                    info = Info;
                }
            }
            """;

        // Act & Assert
        await AssertInheritedNameDescriptorAsync(library);
    }

    [Test]
    [Arguments("public void Deconstruct(out string name) => name = Name;")]
    [Arguments("public void Deconstruct(out string name, out int age) => (name, age) = (Name, 1);")]
    public async Task GivenADeconstructorMarkedCompilerGeneratedThenItCannotOverrideTheExportedSignature(string deconstructor)
    {
        // Arrange
        string library = $$"""
            using System.Runtime.CompilerServices;
            using Fluentify;

            [Fluentify]
            public partial record Person([Descriptor("Named")] string Name)
            {
                [CompilerGenerated]
                {{deconstructor}}
            }
            """;

        // Act & Assert
        await AssertInheritedNameDescriptorAsync(library);
    }

    [Test]
    [Arguments("public readonly int Code = Code;", false)]
    [Arguments("private int Code { get; init; } = Code;", false)]
    [Arguments("protected int Code { get; init; } = Code;", false)]
    [Arguments("internal int Code { get; init; } = Code;", false)]
    [Arguments("public int Code { get; init; } = Code;", false)]
    [Arguments("public readonly int Code = Code;", true)]
    [Arguments("private int Code { get; init; } = Code;", true)]
    public async Task GivenARecordWithAnExplicitPositionalMemberThenItsOtherDescriptorsAreInherited(string member, bool custom)
    {
        // Arrange
        string deconstructor = custom
            ? "public void Deconstruct(out string name, out int code) => (name, code) = (Name, Code);"
            : "public void Deconstruct(out string name, out long code) => (name, code) = (Name, Code);";
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person([Descriptor("Named")] string Name, int Code)
            {
                {{member}}

                public Person([Ignore] string Name, long Code) : this(Name, (int)Code) { }

                {{deconstructor}}
            }
            """;

        // Act & Assert
        await AssertInheritedPositionalMemberAsync(library);
    }

    [Test]
    [Arguments("private new int Code { get; init; } = Code;", "long", "public void Deconstruct(out string name) => name = Name;")]
    [Arguments("protected new int Code { get; init; } = Code;", "long", "public void Deconstruct(out string name, out long code) => (name, code) = (Name, Code);")]
    [Arguments("internal new int Code { get; init; } = Code;", "long", "public void Deconstruct(out string name, out int code) => (name, code) = (Name, Code);")]
    [Arguments("private new readonly int Code = Code;", "in long", "public void Deconstruct(out string name) => name = Name;")]
    public async Task GivenAHiddenBasePropertyMatchingASecondaryConstructorThenDeconstructionIdentifiesThePositionalMember(
        string member,
        string secondary,
        string deconstructor)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            public record Parent
            {
                public long Code { get; init; }
            }

            [Fluentify]
            public partial record Person([Descriptor("Named")] string Name, int Code) : Parent
            {
                {{member}}

                public Person([Ignore] string Name, {{secondary}} Code) : this(Name, (int)Code) { }

                {{deconstructor}}
            }
            """;

        // Act & Assert
        await AssertInheritedPositionalMemberAsync(library);
    }

    [Test]
    [Arguments("public readonly int Code = Code;")]
    [Arguments("public int Code { get; init; } = Code;")]
    public async Task GivenAnExtraDeconstructorMarkedCompilerGeneratedThenItCannotOverrideTheDeclaredMember(string member)
    {
        // Arrange
        string library = $$"""
            using System.Runtime.CompilerServices;
            using Fluentify;

            [Fluentify]
            public partial record Person([Descriptor("Named")] string Name, int Code)
            {
                {{member}}

                public Person([Ignore] string Name, long Code) : this(Name, (int)Code) { }

                public void Deconstruct(out string name, out int code) => (name, code) = (Name, Code);

                [CompilerGenerated]
                public void Deconstruct(out string Name, out long Code) => (Name, Code) = (this.Name, this.Code);
            }
            """;

        // Act & Assert
        await AssertInheritedPositionalMemberAsync(library);
    }

    [Test]
    [Arguments("Descriptor(\"Rename\")", "")]
    [Arguments("Hide", "")]
    [Arguments("Ignore", "")]
    [Arguments("Descriptor(\"Rename\")", "public void Deconstruct(out string name) => name = Name;")]
    [Arguments("Hide", "public void Deconstruct(out string name) => name = Name;")]
    [Arguments("Ignore", "public void Deconstruct(out string name) => name = Name;")]
    public async Task GivenAReferencedRecordThenSecondaryConstructorAttributesDoNotChangeInheritedUpdates(string attribute, string deconstructor)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person(string Name)
            {
                public Person([{{attribute}}] string Name, bool marker) : this(Name) { }

                {{deconstructor}}

                public void Deconstruct(out string Name, out bool marker)
                {
                    Name = this.Name;
                    marker = true;
                }
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(library);

        // Act
        Compilation compilation = Generate("InheritedMetadata", InheritedConsumer, references);

        // Assert
        AssertInheritedSetter(compilation);
    }

    [Test]
    [Arguments("Descriptor(\"Rename\")")]
    [Arguments("Hide")]
    [Arguments("Ignore")]
    public async Task GivenASecondaryInParameterWithThePositionalNameThenItsAttributesAreIgnored(string attribute)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person(string Name)
            {
                public Person([{{attribute}}] in string Name) : this(Name) { }

                public void Deconstruct(out string name) => name = Name;
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(library);

        // Act
        Compilation compilation = Generate("ByReferenceMetadata", InheritedConsumer, references);

        // Assert
        AssertInheritedSetter(compilation);
    }

    [Test]
    [Arguments("")]
    [Arguments("public void Deconstruct(out string name) => name = Name;")]
    public async Task GivenAPositionalInParameterThenTheByValueOverloadDoesNotOverrideItsDescriptor(string deconstructor)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person([Descriptor("Named")] in string Name)
            {
                public Person([Ignore] string Name) : this(in Name) { }

                {{deconstructor}}
            }
            """;

        // Act & Assert
        await AssertInheritedNameDescriptorAsync(library);
    }

    [Test]
    [Arguments("private new int Code { get; init; } = Code;")]
    [Arguments("public new readonly int Code = Code;")]
    public async Task GivenALegacyNameOnlyMarkerThenAnInheritedMemberCannotSelectTheSecondaryConstructor(string member)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            public record Parent
            {
                public long Code { get; init; }
            }

            public record Person([Descriptor("Named")] string Name, int Code) : Parent
            {
                {{member}}

                public Person([Ignore] string Name, long Code) : this(Name, (int)Code) { }
            }

            public static class PersonExtensions
            {
                [Fluentify.Internal.FluentUpdateAttribute(PositionalParameters = "Name,Code")]
                public static Person Named(this Person person, string value) => person with { Name = value };
            }
            """;

        // Act & Assert
        await AssertInheritedPositionalMemberAsync(library);
    }

    [Test]
    [Arguments("int", "long")]
    [Arguments("long", "int")]
    public async Task GivenAmbiguousLegacyDeconstructorsThenTheExportedSetterIdentifiesTheDescriptor(string primary, string secondary)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            public record Person([Descriptor("Named")] string Name, {{primary}} Code)
            {
                private {{primary}} Code { get; init; } = Code;

                public Person([Ignore] string Name, {{secondary}} Code) : this(Name, ({{primary}})Code) { }

                public void Deconstruct(out string name, out int code) => (name, code) = (Name, (int)Code);

                public void Deconstruct(out string name, out long code) => (name, code) = (Name, Code);
            }

            public static class PersonExtensions
            {
                [Fluentify.Internal.FluentUpdateAttribute(PositionalParameters = "Name,Code")]
                public static Person Named(this Person person, string value) => person with { Name = value };
            }
            """;

        // Act & Assert
        await AssertInheritedPositionalMemberAsync(library);
    }

    [Test]
    public async Task GivenALegacyNameOnlyMarkerThenAnUnambiguousInParameterStillSuppliesItsDescriptor()
    {
        // Arrange
        const string Library = """
            using Fluentify;

            public record Person([Descriptor("Named")] in string Name)
            {
                public void Deconstruct(out string name) => name = Name;
            }

            public static class PersonExtensions
            {
                [Fluentify.Internal.FluentUpdateAttribute(PositionalParameters = "Name")]
                public static Person Named(this Person person, string value) => person with { Name = value };
            }
            """;

        // Act & Assert
        await AssertInheritedNameDescriptorAsync(Library);
    }

    [Test]
    [Arguments("")]
    [Arguments("public void Deconstruct(out T name) => name = Name;")]
    public async Task GivenConstructorTypesThatCoincideAfterSpecializationThenOnlyThePositionalAttributesAreInherited(string deconstructor)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person<T>(T Name)
            {
                public Person([Ignore] string Name) : this((T)(object)Name) { }

                {{deconstructor}}
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed partial record User(string Name) : Person<string>(Name)
            {
                public User Update() => this.WithName("Jane");
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(library);

        // Act
        Compilation compilation = Generate("SpecializedMetadata", Consumer, references);

        // Assert
        AssertInheritedSetter(compilation);
    }

    [Test]
    [Arguments("Descriptor(\"Rename\")")]
    [Arguments("Hide")]
    [Arguments("Ignore")]
    public async Task GivenAReferencedNonPositionalRecordThenMatchingDeconstructionDoesNotMakeAConstructorPositional(string attribute)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person
            {
                public Person([{{attribute}}] string Name) => this.Name = Name;

                public string Name { get; init; }

                public void Deconstruct(out string name) => name = Name;
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(library);

        // Act
        Compilation compilation = Generate("NonPositionalMetadata", InheritedConsumer, references);

        // Assert
        AssertInheritedSetter(compilation);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GivenTwoMatchingDeconstructorsThenOnlyPositionalCollectionOptionsAreInherited(bool positional)
    {
        // Arrange
        const string Descriptor = "[Descriptor(Clear = \"ClearNames\")]";
        string primary = positional ? Descriptor : string.Empty;
        string secondary = positional ? string.Empty : Descriptor;
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person({{primary}} string[] Names)
            {
                public Person({{secondary}} string[] Names, bool Enabled) : this(Names) => this.Enabled = Enabled;

                public bool Enabled { get; init; }

                public void Deconstruct(out string[] names) => names = Names;

                public void Deconstruct(out string[] names, out bool enabled)
                {
                    names = Names;
                    enabled = Enabled;
                }
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed partial record User(string[] Names) : Person(Names);
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(library);

        // Act
        Compilation compilation = Generate("CollectionOptionsMetadata", Consumer, references);

        // Assert
        compilation.GlobalNamespace
            .GetTypeMembers("UserExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("ClearNames")
            .Length.ShouldBe(positional ? 1 : 0);
    }

    [Test]
    public async Task GivenAnUnrelatedSetterWithTheSameNameThenTheSecondaryDescriptorIsIgnored()
    {
        // Arrange
        const string Library = """
            using Fluentify;

            [Fluentify]
            public partial record Person(string Name)
            {
                public Person([Descriptor("Rename")] string Name, bool Flag) : this(Name) => this.Flag = Flag;

                [Descriptor("Rename")]
                public bool Flag { get; init; }

                public void Deconstruct(out string name) => name = Name;

                public void Deconstruct(out string name, out bool flag)
                {
                    name = Name;
                    flag = Flag;
                }
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(Library);

        // Act
        Compilation compilation = Generate("SeparateSetterMetadata", InheritedConsumer, references);

        // Assert
        INamedTypeSymbol extensions = compilation.GlobalNamespace
            .GetTypeMembers("UserExtensions")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("WithName")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("Rename")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem()
            .Parameters[1].Type.SpecialType.ShouldBe(SpecialType.System_Boolean);
    }

    [Test]
    public async Task GivenAHiddenPropertyWithCustomDeconstructionThenItsParameterDescriptorIsInherited()
    {
        // Arrange
        const string Library = """
            using Fluentify;

            [Fluentify]
            public partial record Person([property: Hide][param: Descriptor("Named")] string Name)
            {
                public void Deconstruct(out string name) => name = Name;
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed partial record User(string Name) : Person(Name)
            {
                public User Update() => this.Named("Jane");
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(Library);

        // Act
        Compilation compilation = Generate("HiddenMetadata", Consumer, references);

        // Assert
        compilation.GlobalNamespace
            .GetTypeMembers("UserExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("Named")
            .ShouldHaveSingleItem()
            .DeclaredAccessibility.ShouldBe(Accessibility.Internal);
    }

    [Test]
    public async Task GivenADeconstructableNonPositionalRecordThenItsConstructorGuardDoesNotAffectTheInheritedProperty()
    {
        // Arrange
        const string Library = """
            #nullable enable
            using Fluentify;
            using System.Diagnostics.CodeAnalysis;

            [Fluentify]
            public partial record Person
            {
                public Person([DisallowNull] string? Name) => this.Name = Name;

                public string? Name { get; init; }

                public void Deconstruct(out string? name) => name = Name;
            }
            """;
        const string Consumer = """
            #nullable enable
            using Fluentify;

            [Fluentify]
            public sealed partial record User([Shortcut("Clear")] string? Name) : Person(Name!)
            {
                public User Update() => this.Clear();
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(Library);

        // Act
        Compilation compilation = Generate("GuardMetadata", Consumer, references);

        // Assert
        compilation.GlobalNamespace
            .GetTypeMembers("UserExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("Clear")
            .ShouldHaveSingleItem();
    }

    [Test]
    [Arguments("")]
    [Arguments("public void Deconstruct(out string text) => text = Name;")]
    public async Task GivenAReferencedRecordThenThePositionalDescriptorSurvivesCustomDeconstruction(string deconstructor)
    {
        // Arrange
        string library = $$"""
            using Fluentify;

            [Fluentify]
            public partial record Person([Descriptor("Named")] string Name)
            {
                {{deconstructor}}
            }
            """;

        // Act & Assert
        await AssertInheritedNameDescriptorAsync(library);
    }

    [Test]
    public async Task GivenAReferencedCollectionElementThenTheShortcutUsesThePositionalDescriptor()
    {
        // Arrange
        const string Library = """
            using Fluentify;

            public record Item(string Name);

            [Fluentify]
            public sealed partial record Line([Descriptor("Named")] string Name, int Count) : Item(Name)
            {
                public Line([Ignore] string Name, bool marker) : this(Name, 1) { }
            }
            """;
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed record Order([Shortcut("AddLine", Parameters = new[] { nameof(Line.Name) })] Line[] Lines)
            {
                public Order Update() => this.AddLine("Test");
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(Library);

        // Act
        Compilation compilation = Generate("CollectionMetadata", Consumer, references);

        // Assert
        ISymbol shortcut = compilation.GlobalNamespace
            .GetTypeMembers("OrderExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("AddLine")
            .ShouldHaveSingleItem();
        SyntaxNode declaration = await shortcut.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync();
        declaration
            .ToString()
            .ShouldContain("Named(");
    }

    private static async Task AssertInheritedNameDescriptorAsync(string library)
    {
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed partial record User(string Name) : Person(Name)
            {
                public User Update() => this.Named("Jane");
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(library);
        Compilation compilation = Generate("PositionalMetadata", Consumer, references);

        compilation.GlobalNamespace
            .GetTypeMembers("UserExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("Named")
            .ShouldHaveSingleItem();
    }

    private static async Task AssertInheritedPositionalMemberAsync(string library)
    {
        const string Consumer = """
            using Fluentify;

            [Fluentify]
            public sealed partial record User(string Name) : Person(Name, 1)
            {
                public User Update() => this.Named("Jane");
            }
            """;
        ImmutableArray<MetadataReference> references = await GetRecordReferencesAsync(library, LanguageVersion.CSharp10);
        Compilation compilation = Generate("PositionalMemberMetadata", Consumer, references);
        INamedTypeSymbol extensions = compilation.GlobalNamespace
            .GetTypeMembers("UserExtensions")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("Named")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("WithName")
            .ShouldBeEmpty();
    }

    private static void AssertInheritedSetter(Compilation compilation)
    {
        INamedTypeSymbol extensions = compilation.GlobalNamespace
            .GetTypeMembers("UserExtensions")
            .ShouldHaveSingleItem();
        extensions
            .GetMembers("WithName")
            .ShouldHaveSingleItem()
            .DeclaredAccessibility.ShouldBe(Accessibility.Public);
        extensions
            .GetMembers("Rename")
            .ShouldBeEmpty();
    }

    private static async Task<ImmutableArray<MetadataReference>> GetRecordReferencesAsync(string source, LanguageVersion? language = default)
    {
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
        Compilation library = Generate("RecordsLibrary", source, references, language);
        using var stream = new MemoryStream();
        EmitResult result = library.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));

        return references.Add(MetadataReference.CreateFromImage(stream.ToArray()));
    }
}