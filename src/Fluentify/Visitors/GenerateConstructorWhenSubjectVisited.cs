namespace Fluentify.Visitors
{
    using System.Collections.Generic;
    using Fluentify.Model;
    using Fluentify.Syntax;
    using Graphify;
    using Light.GuardClauses;
    using static Fluentify.Visitors.GenerateConstructorWhenSubjectVisited_Resources;

    internal sealed class GenerateConstructorWhenSubjectVisited : ISubjectVisitor<Subject.Graph, Source>
    {
        public IEnumerable<Source> Observe(Subject.Graph instance)
        {
            _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

            return Generate(instance);
        }

        private static IEnumerable<Source> Generate(Subject.Graph instance)
        {
            Subject subject = ((IGraph<Subject>)instance).Root;

            if (subject.IsRecord && subject.IsPartial && !subject.HasDefaultConstructor)
            {
                yield return new Source(subject.GetConstructor(), $"{subject.Name}.ctor");
            }
        }
    }
}