namespace Fluentify.ClassGeneratorTests;

using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;

public sealed partial class WhenShortcutsAreGenerated
{
    [Test]
    [Arguments("Shortcut(\"apply\", 1)", "int", "FLTFY18", "Use a method name that starts with an uppercase letter")]
    [Arguments("Shortcut(\"Apply\", false)", "int", "FLTFY18", "whose value converts implicitly to 'int'")]
    [Arguments("Shortcut(\"Apply\", 1, Configure = \"Missing\")", "int", "FLTFY18", "Check that 'Missing' is readable")]
    [Arguments("Shortcut(\"Apply\", 1)", "int[]", "FLTFY18", "Shortcuts require a writable scalar property")]
    [Arguments("Shortcut(\"ToString\", 1)", "int", "FLTFY19", "Shortcut 'ToString' conflicts with another member or shortcut on 'Settings'")]
    public async Task GivenAnInvalidDeclarationThenTheDiagnosticExplainsTheSpecificProblem(
        string attribute,
        string propertyType,
        string id,
        string expected)
    {
        // Arrange
        string source = $$"""
            using Fluentify;

            [Fluentify]
            public sealed class Settings
            {
                [{{attribute}}]
                public {{propertyType}} Value { get; set; }
            }
            """;

        // Act
        (ImmutableArray<Diagnostic> diagnostics, _) = await GenerateAsync(source);

        // Assert
        AssertError(diagnostics, id, source, attribute);
        diagnostics[0]
            .GetMessage(CultureInfo.InvariantCulture)
            .ShouldContain(expected);
    }
}