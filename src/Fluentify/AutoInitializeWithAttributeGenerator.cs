namespace Fluentify
{
    using System;
    using System.Text;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.Text;
    using static Fluentify.AutoInitializeWithAttributeGenerator_Resources;

    /// <summary>
    /// Generates the AutoInitializeWith attribute, used to denote the static member to call when automatically instantiating a type.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class AutoInitializeWithAttributeGenerator
        : IIncrementalGenerator
    {
        /// <summary>
        /// The name of the attribute that will be output by the generator.
        /// </summary>
        internal const string Name = "AutoInitializeWith";

        /// <summary>
        /// The source code that will be output by the generator.
        /// </summary>
        internal static readonly string Source = AttributeGenerator.CreateStringAttributeSource(
            Name,
            "Factory",
            "factory",
            AttributeTargets.Class,
            AttributeTargets.Parameter,
            AttributeTargets.Property);

        /// <inheritdoc/>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            _ = context.MustNotBeDefault(message: InitializeContextRequired);

            context.RegisterPostInitializationOutput(Generate);
        }

        private static void Generate(IncrementalGeneratorPostInitializationContext context)
        {
            var text = SourceText.From(Source, Encoding.UTF8);

            context.AddSource($"{Name}Attribute.g.cs", text);
        }
    }
}