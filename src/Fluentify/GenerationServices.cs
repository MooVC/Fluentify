namespace Fluentify
{
    using System;
    using System.Collections.Generic;
    using Fluentify.Model;
    using Fluentify.Visitors;
    using Light.GuardClauses;
    using static Fluentify.GenerationServices_Resources;
    using PropertyNode = Fluentify.Model.Subject.Graph.Properties.Property;
    using Type = System.Type;

    internal sealed class GenerationServices : IServiceProvider
    {
        private static readonly Dictionary<Type, object> _visitors = new Dictionary<Type, object>()
        {
            [typeof(IEnumerable<ISubjectVisitor<Subject.Graph, Source>>)] = new ISubjectVisitor<Subject.Graph, Source>[]
            {
                new GenerateConstructorWhenSubjectVisited(),
                new GenerateWithExtensionsWhenSubjectVisited(),
            },
            [typeof(IEnumerable<ISubjectVisitor<PropertyNode, Source>>)] = new ISubjectVisitor<PropertyNode, Source>[]
            {
                new GenerateExtensionsWhenPropertyVisited(),
            },
        };

        public static IServiceProvider Instance { get; } = new GenerationServices();

        public object GetService(Type serviceType)
        {
            _ = serviceType.MustNotBeNull(message: GetServiceServiceTypeRequired);

            _ = _visitors.TryGetValue(serviceType, out object visitors);
            return visitors;
        }
    }
}