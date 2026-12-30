namespace Fluentify.Visitors
{
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using Fluentify.Syntax;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Fluentify.Visitors.GenerateExtensionsWhenPropertyVisited_Resources;
    using Property = Fluentify.Model.Property;
    using PropertyNode = Fluentify.Model.Subject.Graph.Properties.Property;

    internal sealed class GenerateExtensionsWhenPropertyVisited : ISubjectVisitor<PropertyNode, Source>
    {
        public IEnumerable<Source> Observe(PropertyNode instance)
        {
            _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

            return Generate(instance);
        }

        private static IEnumerable<Source> Generate(PropertyNode instance)
        {
            Subject subject = instance._Root;
            Property property = instance._Value;

            bool canGenerate = !property.IsIgnored
                && (subject.IsRecord || subject.HasDefaultConstructor)
                && !subject.Properties.Any(other => !other.IsIgnored && other.Name != property.Name && other.Descriptor == property.Descriptor);

            if (!canGenerate)
            {
                yield break;
            }

            Snippet source = property.GetExtensions(subject, member => GetScalarBody(member, subject));

            if (!source.IsEmpty)
            {
                yield return new Source(source, $"{subject.Name}Extensions.{property.Descriptor}");
            }
        }

        private static string GetScalarBody(Property property, Subject subject)
        {
            Snippet body = subject.IsRecord
                ? Snippet
                    .From(Configuration.Options, $"{property.Identifier} = {property.ValueParameter},")
                    .Block(Configuration.Options, "return subject with")
                    .Append(';')
                : GetClassInitializer(property, subject);

            return property.AddValueNullCheck(body, property.ValueParameter, property.ValueParameter);
        }

        private static Snippet GetClassInitializer(Property property, Subject subject)
        {
            string[] initializers = subject.Properties
                .OrderBy(member => member.Name)
                .Select(member => member == property ? $"{member.Identifier} = {property.ValueParameter}," : $"{member.Identifier} = subject.{member.Identifier},")
                .ToArray();
            var type = subject.Type.ToSymbol(subject.SupportsNullableReferenceTypes);

            return Snippet
                .From(Configuration.Options, initializers)
                .Block(Configuration.Options, $"return new {type.ToSnippet(Configuration.Options)}")
                .Append(';');
        }
    }
}