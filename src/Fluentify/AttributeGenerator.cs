namespace Fluentify
{
    using System;
    using System.Linq;
    using System.Text;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.Text;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Fluentify.AttributeGenerator_Resources;
    using Attribute = System.Attribute;

    /// <summary>
    /// Serves as a template for attribute generation.
    /// </summary>
    public abstract class AttributeGenerator
        : IIncrementalGenerator
    {
        private readonly string _name;
        private readonly AttributeTargets[] _targets;

        /// <summary>
        /// Serves as a template for attribute generation.
        /// </summary>
        /// <param name="name">The name of the attribute.</param>
        /// <param name="targets">The AttributeTargets for the attribute.</param>
        private protected AttributeGenerator(string name, params AttributeTargets[] targets)
        {
            _name = name;
            _targets = targets;
        }

        /// <inheritdoc/>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            _ = context.MustNotBeDefault(message: InitializeContextRequired);

            context.RegisterPostInitializationOutput(Generate);
        }

        internal static string CreateStringAttributeSource(string name, string property, string parameter, params AttributeTargets[] targets)
        {
            return CreateSource(CreateStringAttributeDeclaration(name, property, parameter, targets));
        }

        internal static Class CreateStringAttributeDeclaration(string name, string property, string parameter, params AttributeTargets[] targets)
        {
            string message = SymbolDisplay.FormatLiteral(ConstructorArgumentRequired, quote: true);

            return CreateDeclaration(name, targets)
                .WithConstructors(constructor => constructor.WithBody($"{property} = string.Empty;"))
                .WithConstructors(constructor => constructor
                    .WithParameters(argument => argument
                        .Named(parameter)
                        .OfType(typeof(string)))
                    .WithBody($"{property} = {parameter} ?? throw new global::System.ArgumentNullException(nameof({parameter}), {message});"))
                .WithProperties(member => member
                    .Named(property)
                    .OfType(typeof(string))
                    .WithBehaviours(accessors => accessors.WithSet(setter => setter.WithMode(Property.Methods.Setter.Modes.ReadOnly))));
        }

        internal static Class CreateDeclaration(string name, params AttributeTargets[] targets)
        {
            return CreateDeclaration(name, allowMultiple: false, targets);
        }

        internal static Class CreateDeclaration(string name, bool allowMultiple, params AttributeTargets[] targets)
        {
            Symbol targetType = typeof(AttributeTargets);
            string qualifiedTarget = targetType.ToSnippet(Configuration.Options.Types);
            string targetExpression = string.Join(" | ", targets.Select(target => $"{qualifiedTarget}.{target}"));

            return Class.Undefined
                .Named($"{name}Attribute")
                .IsPartial(false)
                .WithExtensibility(Modifiers.Sealed)
                .WithScope(Scopes.Internal)
                .DerivesFrom(typeof(Attribute))
                .AttributedWith(usage => usage
                    .Named(typeof(AttributeUsageAttribute))
                    .WithArguments(
                        (Name: string.Empty, Value: targetExpression),
                        (Name: nameof(AttributeUsageAttribute.Inherited), Value: "false"),
                        (Name: nameof(AttributeUsageAttribute.AllowMultiple), Value: allowMultiple ? "true" : "false")));
        }

        internal static Snippet CreateSource(Class declaration, Qualifier @namespace = default)
        {
            return Definition.Undefined
                .From(@namespace ?? typeof(AttributeGenerator))
                .For<Class>(_ => declaration)
                .ToSnippet(Configuration.Options);
        }

        private void Generate(IncrementalGeneratorPostInitializationContext context)
        {
            string source = CreateSource(CreateDeclaration(_name, _targets));
            var text = SourceText.From(source, Encoding.UTF8);

            context.AddSource($"{_name}Attribute.g.cs", text);
        }
    }
}