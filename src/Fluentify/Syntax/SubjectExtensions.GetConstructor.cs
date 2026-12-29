namespace Fluentify.Syntax
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;

    using static Fluentify.Syntax.SubjectExtensions_Resources;

    using Attribute = MooVC.Syntax.CSharp.Attribute;
    using Generic = MooVC.Syntax.CSharp.Generic;
    using Type = MooVC.Syntax.CSharp.Type;

    /// <summary>
    /// Provides extensions relating to <see cref="Subject"/>.
    /// </summary>
    internal static partial class SubjectExtensions
    {
        /// <summary>
        /// Gets the source code needed to add the default constructor to the <paramref name="subject"/>.
        /// </summary>
        /// <param name="subject">The <see cref="Subject"/> to which the default constructor is to be added.</param>
        /// <returns>
        /// The source code needed to add the default constructor to the <paramref name="subject"/>.
        /// </returns>
        public static Snippet GetConstructor(this Subject subject)
        {
            _ = subject.MustNotBeNull(message: GetConstructorSubjectRequired);

            Declaration declaration = Declaration.Unspecified
                .Named(subject.Name)
                .WithArguments(subject.Generics
                    .Select(generic => Generic.Undefined.Named(generic.Name))
                    .ToArray());
            IEnumerable<string> arguments = subject.ConstructorArguments.Count > 0
                ? subject.ConstructorArguments
                : subject.Properties
                    .Select(property => property.Kind.Type.ToSymbol(subject.SupportsNullableReferenceTypes))
                    .Select(type => $"default({type.ToSnippet(Configuration.Options)})");
            Snippet[] initializers = arguments
                .Select(argument => Snippet.From(Configuration.Options, argument))
                .ToArray();

            Attribute attribute = (Symbol)(Name: "SetsRequiredMembersAttribute", Qualifier: "System.Diagnostics.CodeAnalysis");
            Constructor constructor = Constructor.Undefined
                .WithInitializer(Constructor.Initializers.This)
                .WithArguments(initializers)
                .AttributedWith(attribute.WithCondition("NET7_0_OR_GREATER"))
                .SuppressWarnings("CS8604");
            Type nested = Record.Undefined
                .Named(declaration)
                .WithExtensibility(Modifiers.Implicit)
                .WithScope(Scopes.Unspecified)
                .WithConstructors(constructor);

            foreach (Nesting parent in subject.Nesting.Reverse())
            {
                nested = NestConstructor(parent, nested);
            }

            return nested.ToSnippet(Configuration.Options);
        }

        private static Type NestConstructor(Nesting parent, Type nested)
        {
            Declaration declaration = parent.Qualification;

            switch (parent.Declaration)
            {
                case "partial class":
                    return Class.Undefined
                        .Named(declaration)
                        .WithExtensibility(Modifiers.Implicit)
                        .WithScope(Scopes.Unspecified)
                        .Containing(nested);
                case "partial interface":
                    return Interface.Undefined
                        .Named(declaration)
                        .WithScope(Scopes.Unspecified)
                        .Containing(nested);
                case "partial record":
                    return Record.Undefined
                        .Named(declaration)
                        .WithExtensibility(Modifiers.Implicit)
                        .WithScope(Scopes.Unspecified)
                        .Containing(nested);
                case "partial record struct":
                    return NestInStruct(Struct.Kinds.Record);
                case "partial struct":
                    return NestInStruct(Struct.Kinds.Default);
                case "readonly partial record struct":
                    return NestInStruct(Struct.Kinds.ReadOnly + Struct.Kinds.Record);
                case "readonly partial struct":
                    return NestInStruct(Struct.Kinds.ReadOnly);
                case "readonly ref partial struct":
                    return NestInStruct(Struct.Kinds.ReadOnly + Struct.Kinds.Ref);
                case "ref partial struct":
                    return NestInStruct(Struct.Kinds.Ref);
                default:
                    throw new InvalidOperationException(string.Format(ConstructorNestingUnsupported, parent.Declaration));
            }

            Struct NestInStruct(Struct.Kinds kind)
            {
                return Struct.Undefined
                    .Named(declaration)
                    .WithBehavior(kind)
                    .WithScope(Scopes.Unspecified)
                    .Containing(nested);
            }
        }
    }
}