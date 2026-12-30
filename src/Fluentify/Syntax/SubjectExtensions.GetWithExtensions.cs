namespace Fluentify.Syntax
{
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis.CSharp;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Fluentify.Syntax.SubjectExtensions_Resources;
    using Property = Fluentify.Model.Property;

    internal static partial class SubjectExtensions
    {
        /// <summary>
        /// Gets the source code needed to add the With extension to the <paramref name="subject"/>.
        /// </summary>
        /// <param name="subject">The <see cref="Subject"/> to which the With extension is to be added.</param>
        /// <returns>
        /// The source code needed to add the With extension to the <paramref name="subject"/>.
        /// </returns>
        public static Snippet GetWithExtensions(this Subject subject)
        {
            _ = subject.MustNotBeNull(message: GetWithExtensionsSubjectRequired);

            var type = subject.Type.ToSymbol(subject.SupportsNullableReferenceTypes);
            Symbol function = (Name: "Func", Qualifier: "System");
            HashSet<string> reserved = PropertyExtensions.GetReservedNames(subject);
            (Property Property, string Name)[] properties = subject.Properties
                .OrderBy(property => property.Name)
                .Select(property => (Property: property, Name: ReserveParameterName(property.Name, reserved)))
                .ToArray();

            Parameter receiver = Parameter.Undefined
                .Named("Subject")
                .OfType(type)
                .WithModifier(Parameter.Modes.This);
            Parameter[] parameters = properties
                .Select(property => Parameter.Undefined
                    .Named(property.Name)
                    .OfType(function.WithArguments(property.Property.Kind.Type.ToSymbol(subject.SupportsNullableReferenceTypes)))
                    .DefaultedTo("default"))
                .Prepend(receiver)
                .ToArray();

            Method method = Method.Undefined
                .Named(subject.GetExtensionDeclaration("With"))
                .WithExtensibility(Modifiers.Static)
                .WithScope(Scopes.Internal)
                .Accepts(parameters)
                .Returns(Result.Void.OfType(type))
                .WithBody(BuildWithBody(type, properties));

            return subject.ToExtensionSource(method);
        }

        private static Snippet BuildWithBody(Symbol type, (Property Property, string Name)[] properties)
        {
            IEnumerable<string> assignments = properties.Select(property =>
                $"var {property.Name}Value = global::System.Object.ReferenceEquals({property.Name}, null) ? subject.{property.Property.Identifier} : {property.Name}();");
            IEnumerable<string> checks = properties
                .Select(property => property.Property.GetValueNullCheck($"{property.Name}Value", property.Name.TrimStart('@')))
                .Where(check => !string.IsNullOrEmpty(check));
            IEnumerable<string> initializers = properties.Select(property => $"{property.Property.Identifier} = {property.Name}Value,");

            var guard = Snippet.From(Configuration.Options, PropertyExtensions.GetParameterNullCheck("subject", "subject"));
            Snippet result = Snippet
                .From(Configuration.Options, initializers.ToArray())
                .Block(Configuration.Options, $"return new {type.ToSnippet(Configuration.Options)}")
                .Append(';');

            return Snippet.Blank.Combine(
                Configuration.Options,
                guard,
                Snippet.From(Configuration.Options, assignments.ToArray()),
                Snippet.From(Configuration.Options, checks.ToArray()),
                result);
        }

        private static string ReserveParameterName(string property, HashSet<string> reserved)
        {
            if (string.IsNullOrEmpty(property))
            {
                return property;
            }

            string name = string.Concat(char.ToLowerInvariant(property[0]), property.Substring(1));
            string candidate = name;
            int suffix = 1;

            while (reserved.Contains(candidate) || reserved.Contains($"@{candidate}") || reserved.Contains($"{candidate}Value"))
            {
                candidate = $"{name}{suffix++}";
            }

            _ = reserved.Add(candidate);
            _ = reserved.Add($"{candidate}Value");
            bool escape = candidate.IsReserved() || SyntaxFacts.GetKeywordKind(candidate) != SyntaxKind.None;

            return escape ? $"@{candidate}" : candidate;
        }
    }
}