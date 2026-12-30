namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;
using static Fluentify.ClassGeneratorTests.CollectionUpdateTests;

public sealed class WhenDictionaryUpdatesAreGenerated
{
    [Test]
    [Arguments("Generic.Dictionary", "@dynamic", "string", 1)]
    [Arguments("Generic.Dictionary", "string", "@dynamic", 2)]
    [Arguments("Immutable.IImmutableDictionary", "@dynamic", "string", 1)]
    [Arguments("Immutable.IImmutableDictionary", "string", "@dynamic", 2)]
    public async Task GivenATypeParameterNamedDynamicThenUpdatesPreserveItsType(string dictionary, string key, string value, int position)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings<@dynamic>
                where @dynamic : class
            {
                [Descriptor(Set = "Store", Remove = "Forget", Replace = "ReplaceHeaders")]
                public System.Collections.{{dictionary}}<{{key}}, {{value}}> Headers { get; set; }
            }

            public static class Consumer
            {
                public static Settings<string> Update(Settings<string> settings) => settings
                    .ReplaceHeaders(new KeyValuePair<string, string>("A", "one"))
                    .Store("B", "two")
                    .Forget("A");
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Records.ReferenceAssemblies, source);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol store = extensions
            .GetMembers("Store")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        store.Parameters[position].Type.TypeKind.ShouldBe(TypeKind.TypeParameter);
    }

    [Test]
    [Arguments("Generic.Dictionary")]
    [Arguments("Immutable.IImmutableDictionary")]
    public async Task GivenDynamicKeysAndValuesThenTheGuardsAreStaticallyBound(string dictionary)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [Descriptor(Set = "Store", Remove = "Forget", Replace = "ReplaceHeaders")]
                public System.Collections.{{dictionary}}<dynamic, dynamic> Headers { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(Records.ReferenceAssemblies, source);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol store = extensions
            .GetMembers("Store")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        string declaration = (await store.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain("ThrowIfNull((object)key, \"key\")");
        declaration.ShouldContain("ThrowIfNull((object)value, \"value\")");
    }

    [Test]
    [Arguments("class")]
    [Arguments("System.IDisposable")]
    public async Task GivenANonNullableTypeConstraintThenTheDictionaryValueIsGuarded(string constraint)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings<TValue>
                where TValue : {{constraint}}
            {
                [Descriptor(Set = "Store")]
                public Dictionary<string, TValue> Values { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol store = extensions
            .GetMembers("Store")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        string declaration = (await store.DeclaringSyntaxReferences
            .Single()
            .GetSyntaxAsync())
            .ToString();
        declaration.ShouldContain("ThrowIfNull(value, \"value\")");
    }

    [Test]
    [Arguments("Generic.Dictionary")]
    [Arguments("Immutable.ImmutableDictionary")]
    public async Task GivenReservedValueNamesThenTheSetterAndDictionaryUpdatesAgreeOnTheAvailableNames(string type)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings<value, value1, values>
            {
                [Descriptor(Set = "Put", Replace = "ReplaceHeaders")]
                public System.Collections.{{type}}<string, value> Headers { get; set; }

                public Settings<value, value1, values> Update(value text) => this
                    .WithHeaders(value2: Headers)
                    .ReplaceHeaders(values1: new[] { new KeyValuePair<string, value>("A", text) })
                    .Put(key: "B", value2: text);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, _) = await GenerateAsync(Records.ReferenceAssemblies, source);

        // Assert
        diagnostics.ShouldBeEmpty();
    }

    [Test]
    [Arguments("Dictionary", "", "WithHeaders")]
    [Arguments("SortedDictionary", "[Descriptor(\"HeadersFrom\")]", "HeadersFrom")]
    [Arguments("SortedList", "", "WithHeaders")]
    public async Task GivenNoCollectionOptionsThenDefaultAndNullStillBindToTheEntryArray(string type, string descriptor, string method)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                {{descriptor}}
                public {{type}}<string, int> Headers { get; set; }

                public Settings AppendDefault() => this.{{method}}(default);

                public Settings AppendNull() => this.{{method}}(null);
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, INamedTypeSymbol extensions) = await GenerateAsync(source);

        // Assert
        diagnostics.ShouldBeEmpty();
        IMethodSymbol append = extensions
            .GetMembers(method)
            .OfType<IMethodSymbol>()
            .Where(overload => overload.DeclaredAccessibility == Accessibility.Public)
            .ShouldHaveSingleItem();
        append.Parameters[1].IsParams.ShouldBeTrue();
    }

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

    [Test]
    [Arguments("Generic.Dictionary")]
    [Arguments("Immutable.ImmutableDictionary")]
    public async Task GivenTypeParametersMatchingDictionaryIdentifiersThenUpdatesAvoidNameConflicts(string type)
    {
        // Arrange
        string source = $$"""
            using System.Collections.Generic;
            using Fluentify;

            [Fluentify]
            public sealed class Settings<key, key1, entry, current, storedKey, updated, _>
                where key : class
                where entry : class
            {
                [Descriptor(Set = "Store", Remove = "Forget", Clear = "ClearHeaders", Replace = "ReplaceHeaders")]
                public System.Collections.{{type}}<key, entry> Headers { get; set; }

                public Settings<key, key1, entry, current, storedKey, updated, _> Update(key name, entry text) => this
                    .WithHeaders(value: Headers)
                    .ReplaceHeaders(values: new[] { new KeyValuePair<key, entry>(name, text) })
                    .Store(key2: name, value: text)
                    .Forget(key2: name)
                    .ClearHeaders();
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, _) = await GenerateAsync(Records.ReferenceAssemblies, source);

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