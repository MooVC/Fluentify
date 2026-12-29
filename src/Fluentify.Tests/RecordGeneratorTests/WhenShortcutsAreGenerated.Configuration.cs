namespace Fluentify.RecordGeneratorTests;

using System.Collections.Immutable;
using Fluentify.Snippets;
using Microsoft.CodeAnalysis;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("true")]
    [Arguments("typeof(Defaults), nameof(Defaults.Enabled)")]
    public async Task GivenAConfiguredPositionalParameterThenOnlyTheTypedBuilderShortcutIsGenerated(string value)
    {
        // Arrange
        string source = $$"""
            #nullable enable
            using System;
            using Fluentify;

            public static class Defaults
            {
                public static bool Enabled => true;
            }

            public sealed class Options<T> { }

            [Fluentify]
            public sealed record Settings<T>(
                [Shortcut("Enable", {{value}}, Configure = nameof(Settings<T>.Details))] bool IsEnabled,
                Options<T>? Details)
            {
                public Settings<T> Configure(Func<Options<T>?, Options<T>?> builder) => this.Enable(builder);
            }
            """;
        ImmutableArray<MetadataReference> references = await Records.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);

        // Act
        Compilation compilation = Generate("ConfiguredRecordShortcuts", source, references);

        // Assert
        IMethodSymbol shortcut = compilation.GlobalNamespace
            .GetTypeMembers("SettingsExtensions")
            .ShouldHaveSingleItem()
            .GetMembers("Enable")
            .OfType<IMethodSymbol>()
            .ShouldHaveSingleItem();
        shortcut.Parameters.Length.ShouldBe(2);
        shortcut.Parameters[1].Type
            .ToDisplayString()
            .ShouldBe("System.Func<Options<T>?, Options<T>?>");
    }
}