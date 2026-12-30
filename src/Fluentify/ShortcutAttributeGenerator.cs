namespace Fluentify
{
    using System;
    using System.Text;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.Text;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Fluentify.ShortcutAttributeGenerator_Resources;
    using SetterMode = MooVC.Syntax.CSharp.Property.Methods.Setter.Modes;
    using Type = System.Type;

    /// <summary>
    /// Generates the Shortcut attribute for named values, nullable property resets and collection additions.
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

        private static Constructor[] CreateConstructors()
        {
            string declaringTypeRequired = SymbolDisplay.FormatLiteral(ConstructorDeclaringTypeRequired, quote: true);
            string memberNameRequired = SymbolDisplay.FormatLiteral(ConstructorMemberNameRequired, quote: true);
            string nameRequired = SymbolDisplay.FormatLiteral(ConstructorNameRequired, quote: true);
            string valueRequired = SymbolDisplay.FormatLiteral(ConstructorValueRequired, quote: true);

            Constructor named = Constructor.Undefined.WithParameters((Name: "name", Type: typeof(string)));
            Constructor chained = named
                .WithInitializer(Constructor.Initializers.This)
                .WithArguments("name");

            return new[]
            {
                named.WithBody($"Name = ValidateName(name, nameof(name), {nameRequired});"),
                chained
                    .WithParameters((Name: "value", Type: typeof(object)))
                    .WithBody($"Value = value ?? throw new global::System.ArgumentNullException(nameof(value), {valueRequired});"),
                chained
                    .WithParameters((Name: "declaringType", Type: typeof(Type)), (Name: "memberName", Type: typeof(string)))
                    .WithBody(Snippet.From(
                        Configuration.Options,
                        $"DeclaringType = declaringType ?? throw new global::System.ArgumentNullException(nameof(declaringType), {declaringTypeRequired});",
                        $"MemberName = ValidateName(memberName, nameof(memberName), {memberNameRequired});")),
            };
        }

        private static Property CreateProperty(string name, Symbol type, SetterMode mode)
        {
            return Property.Undefined
                .Named(name)
                .OfType(type)
                .WithBehaviours(accessors => accessors.WithSet(setter => setter.WithMode(mode)));
        }

        private static string CreateSource()
        {
            Class shortcut = AttributeGenerator
                .CreateDeclaration(Name, allowMultiple: true, AttributeTargets.Parameter, AttributeTargets.Property)
                .WithConstructors(CreateConstructors())
                .WithProperties(
                    CreateProperty("Configure", typeof(string), SetterMode.Set),
                    CreateProperty("DeclaringType", typeof(Type), SetterMode.ReadOnly),
                    CreateProperty("MemberName", typeof(string), SetterMode.ReadOnly),
                    CreateProperty("Name", typeof(string), SetterMode.ReadOnly),
                    CreateProperty("Parameters", typeof(string[]), SetterMode.Set),
                    CreateProperty("Value", typeof(object), SetterMode.ReadOnly))
                .WithMethods(CreateValidationMethod());
            Class marker = AttributeGenerator.CreateDeclaration("NamedValue", AttributeTargets.Method);

            return Snippet.Blank.Combine(
                Configuration.Options,
                AttributeGenerator.CreateSource(shortcut),
                AttributeGenerator.CreateSource(marker, "Fluentify.Internal"));
        }

        private static Method CreateValidationMethod()
        {
            Snippet nullCheck = Snippet
                .From(Configuration.Options, "throw new global::System.ArgumentNullException(parameterName, message);")
                .Block(Configuration.Options, "if (value == default)");
            Snippet blankCheck = Snippet
                .From(Configuration.Options, "throw new global::System.ArgumentException(message, parameterName);")
                .Block(Configuration.Options, "if (string.IsNullOrWhiteSpace(value))");

            return Method.Undefined
                .Named("ValidateName")
                .WithScope(Scopes.Private)
                .WithExtensibility(Modifiers.Static)
                .Accepts(
                    (Name: "value", Type: typeof(string)),
                    (Name: "parameterName", Type: typeof(string)),
                    (Name: "message", Type: typeof(string)))
                .Returns(Result.Void.OfType(typeof(string)))
                .WithBody(Snippet.Blank.Combine(Configuration.Options, nullCheck, blankCheck, "return value;"));
        }

        private static void Generate(IncrementalGeneratorPostInitializationContext context)
        {
            var text = SourceText.From(Source, Encoding.UTF8);

            context.AddSource($"{Name}Attribute.g.cs", text);
        }
    }
}