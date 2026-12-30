namespace Fluentify
{
    using System;
    using System.Text;
    using System.Text.RegularExpressions;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.Text;
    using MooVC.Syntax.CSharp;
    using static Fluentify.DescriptorAttributeGenerator_Resources;

    /// <summary>
    /// Generates the Descriptor attribute for naming property updates and optional collection operations.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class DescriptorAttributeGenerator
        : IIncrementalGenerator
    {
        /// <summary>
        /// The name of the property that specifies the collection clearing method.
        /// </summary>
        internal const string Clear = "Clear";

        /// <summary>
        /// The name of the attribute that will be output by the generator.
        /// </summary>
        internal const string Name = "Descriptor";

        /// <summary>
        /// The name of the property that specifies the dictionary removal method.
        /// </summary>
        internal const string Remove = "Remove";

        /// <summary>
        /// The name of the property that specifies the collection replacement method.
        /// </summary>
        internal const string Replace = "Replace";

        /// <summary>
        /// The name of the property that specifies the dictionary assignment method.
        /// </summary>
        internal const string Set = "Set";

        /// <summary>
        /// The source code that will be output by the generator.
        /// </summary>
        internal static readonly string Source = CreateSource();

        /// <summary>
        /// The pattern applied to the value supplied to the Descriptor, ensuring the value specified is suitable for use as an extension method name.
        /// </summary>
        internal static readonly Regex Pattern = new Regex("^[A-Z][a-zA-Z0-9]*$", RegexOptions.Compiled);

        /// <inheritdoc/>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            _ = context.MustNotBeDefault(message: InitializeContextRequired);

            context.RegisterPostInitializationOutput(Generate);
        }

        private static Property CreateProperty(string name)
        {
            return Property.Undefined
                .Named(name)
                .OfType(typeof(string))
                .WithBehaviours(accessors => accessors.WithSet(setter => setter.WithMode(Property.Methods.Setter.Modes.Set)));
        }

        private static string CreateSource()
        {
            Class descriptor = AttributeGenerator
                .CreateStringAttributeDeclaration(Name, "Value", "value", AttributeTargets.Parameter, AttributeTargets.Property)
                .WithProperties(CreateProperty(Clear), CreateProperty(Remove), CreateProperty(Replace), CreateProperty(Set));

            return AttributeGenerator.CreateSource(descriptor);
        }

        private static void Generate(IncrementalGeneratorPostInitializationContext context)
        {
            var text = SourceText.From(Source, Encoding.UTF8);

            context.AddSource($"{Name}Attribute.g.cs", text);
        }
    }
}