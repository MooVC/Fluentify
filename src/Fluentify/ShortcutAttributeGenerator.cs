namespace Fluentify;

using System.Text;
using Light.GuardClauses;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using static Fluentify.ShortcutAttributeGenerator_Resources;

/// <summary>
/// Generates the Shortcut attribute for naming an extension method that assigns a constant or a static member's value.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ShortcutAttributeGenerator
    : IIncrementalGenerator
{
    /// <summary>
    /// The name of the attribute that will be output by the generator.
    /// </summary>
    internal const string Name = "Shortcut";

    /// <summary>
    /// The source code that will be output by the generator.
    /// </summary>
    internal static readonly string Source = CreateSource();

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        _ = context.MustNotBeDefault(message: InitializeContextRequired);

        context.RegisterPostInitializationOutput(Generate);
    }

    private static string CreateSource()
    {
        string declaringTypeRequired = SymbolDisplay.FormatLiteral(ConstructorDeclaringTypeRequired, quote: true);
        string memberNameRequired = SymbolDisplay.FormatLiteral(ConstructorMemberNameRequired, quote: true);
        string nameRequired = SymbolDisplay.FormatLiteral(ConstructorNameRequired, quote: true);
        string valueRequired = SymbolDisplay.FormatLiteral(ConstructorValueRequired, quote: true);

        return $$"""
            namespace Fluentify
            {
                [global::System.AttributeUsageAttribute(
                    global::System.AttributeTargets.Parameter | global::System.AttributeTargets.Property,
                    Inherited = false,
                    AllowMultiple = true)]
                internal sealed class {{Name}}Attribute
                    : global::System.Attribute
                {
                    public {{Name}}Attribute(string name, object value)
                    {
                        Name = ValidateName(name, nameof(name), {{nameRequired}});
                        Value = value ?? throw new global::System.ArgumentNullException(nameof(value), {{valueRequired}});
                    }

                    public {{Name}}Attribute(string name, global::System.Type declaringType, string memberName)
                    {
                        Name = ValidateName(name, nameof(name), {{nameRequired}});
                        DeclaringType = declaringType ?? throw new global::System.ArgumentNullException(nameof(declaringType), {{declaringTypeRequired}});
                        MemberName = ValidateName(memberName, nameof(memberName), {{memberNameRequired}});
                    }

                    public global::System.Type DeclaringType { get; }

                    public string MemberName { get; }

                    public string Name { get; }

                    public object Value { get; }

                    private static string ValidateName(string value, string parameterName, string message)
                    {
                        if (value == null)
                        {
                            throw new global::System.ArgumentNullException(parameterName, message);
                        }

                        if (string.IsNullOrWhiteSpace(value))
                        {
                            throw new global::System.ArgumentException(message, parameterName);
                        }

                        return value;
                    }
                }
            }

            namespace Fluentify.Internal
            {
                [global::System.AttributeUsageAttribute(global::System.AttributeTargets.Method, Inherited = false)]
                internal sealed class NamedValueAttribute : global::System.Attribute
                {
                }
            }
            """;
    }

    private static void Generate(IncrementalGeneratorPostInitializationContext context)
    {
        var text = SourceText.From(Source, Encoding.UTF8);

        context.AddSource($"{Name}Attribute.g.cs", text);
    }
}