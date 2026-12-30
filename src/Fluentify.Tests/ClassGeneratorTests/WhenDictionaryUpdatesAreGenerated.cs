namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using static Fluentify.ClassGeneratorTests.CollectionUpdateTests;

public sealed class WhenDictionaryUpdatesAreGenerated
{
    [Test]
    [Arguments("Generic.Dictionary")]
    [Arguments("Generic.SortedDictionary")]
    [Arguments("Generic.SortedList")]
    [Arguments("Immutable.ImmutableDictionary")]
    [Arguments("Immutable.ImmutableSortedDictionary")]
    [Arguments("Immutable.IImmutableDictionary")]
    public async Task GivenASupportedDictionaryThenAllUpdatesCompileWithCSharp73(string type)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor("HeadersFrom", Set = "WithHeader", Remove = "WithoutHeader", Clear = "ClearHeaders", Replace = "ReplaceHeaders")]
                public System.Collections.{{type}}<int, string> Headers { get; set; }

                public Settings Update() => this
                    .HeadersFrom(Headers)
                    .ReplaceHeaders(new KeyValuePair<int, string>(1, "one"))
                    .WithHeader(key: 2, value: "two")
                    .WithoutHeader(key: 1)
                    .ClearHeaders();
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Records.ReferenceAssemblies, source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithHeaders")
            .ShouldBeEmpty();
        AssertUpdate(extensions, "WithHeader", SpecialType.System_Int32, SpecialType.System_String);
        AssertUpdate(extensions, "WithoutHeader", SpecialType.System_Int32);
    }

    [Test]
    [Arguments("", false, false)]
    [Arguments("[Descriptor(Set = \"WithHeader\")]", true, false)]
    [Arguments("[Descriptor(Remove = \"WithoutHeader\")]", false, true)]
    public async Task GivenOptionalNamesThenOnlyTheRequestedKeyOperationsAreAdded(string descriptor, bool set, bool remove)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                {{descriptor}}
                public Dictionary<string, int> Headers { get; set; }

                public Settings Append() => this.WithHeaders(new KeyValuePair<string, int>("Count", 3));
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        extensions
            .GetMembers("WithHeader")
            .IsEmpty.ShouldBe(!set);
        extensions
            .GetMembers("WithoutHeader")
            .IsEmpty.ShouldBe(!remove);
    }

    [Test]
    public async Task GivenAConstrainedGenericDictionaryThenKeyAndValueTypesAreInferred()
    {
        // Arrange
        const string Source = """
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings<TKey, TValue>
                where TKey : class
                where TValue : struct
            {
                [Descriptor(Set = "Store", Remove = "Forget")]
                public Dictionary<TKey, TValue?> Values { get; set; }

                public Settings<TKey, TValue> Update(TKey key) => this
                    .Store(key, default)
                    .Forget(key);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, _) = await GenerateAsync(Source);

        // Assert
        diagnostics.ShouldBeEmpty();
    }

    private static void AssertUpdate(INamedTypeSymbol extensions, string name, params SpecialType[] types)
    {
        IMethodSymbol method = extensions
            .GetMembers(name)
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        method.IsExtensionMethod.ShouldBeTrue();
        method.DeclaredAccessibility.ShouldBe(Accessibility.Public);
        method.Parameters
            .Skip(1)
            .Select(parameter => parameter.Type.SpecialType)
            .ShouldBe(types);
        method
            .GetAttributes()
            .ShouldContain(attribute => attribute.AttributeClass!.Name == "FluentUpdateAttribute");
    }
}