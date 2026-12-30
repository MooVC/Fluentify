namespace Fluentify.Syntax
{
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Generic = Fluentify.Model.Generic;
    using Property = Fluentify.Model.Property;
    using Type = Fluentify.Model.Type;

    internal static partial class PropertyExtensions
    {
        private static Snippet GetExtensionSource(this Property property, Subject subject, List<Method> methods)
        {
            if (methods.Count == 0)
            {
                return Snippet.Empty;
            }

            Snippet extensions = subject.ToExtensionSource(methods.ToArray());

            if (property.Kind.Type.DynamicSetters.Count == 0)
            {
                return extensions;
            }

            Snippet dispatch = property
                .GetSetterOverloads(subject)
                .Block(Configuration.Options, $"static partial class {subject.GetExtensionClassName()}");

            return Snippet.Blank.Combine(Configuration.Options, extensions, dispatch);
        }

        private static string GetBuilderAssignment(this Property property, Subject subject, Type type)
        {
            if (!type.UsesDynamicDispatch && type.ArgumentCast.Length != 0 && type.Name != "object")
            {
                return $"{property.Descriptor}(subject, {property.ValueParameter}: {type.ArgumentCast}instance)";
            }

            return type.DynamicSetters.Count == 0
                ? $"subject.{property.Descriptor}({type.BuilderArgumentCast}instance)"
                : $"{property.GetDispatcherName(subject)}.Apply(subject, instance)";
        }

        private static string GetDispatcherName(this Property property, Subject subject)
        {
            return $"__{property.Descriptor}Dispatch{GetSubjectParameters(subject).ToParameters()}";
        }

        private static Generic[] GetSubjectParameters(Subject subject)
        {
            return subject.Nesting
                .SelectMany(parent => parent.Generics)
                .Concat(subject.Generics)
                .ToArray();
        }

        private static Snippet GetSetterOverloads(this Property property, Subject subject)
        {
            string type = subject.Type.ToString(subject.SupportsNullableReferenceTypes);
            string name = property.GetDispatcherName(subject);
            string constraints = GetConstraints(GetSubjectParameters(subject));
            IReadOnlyList<DynamicSetter> setters = property.Kind.Type.DynamicSetters;
            string fallback = setters.Any(setter => setter.IsCatchAll)
                ? $"subject.{property.Descriptor}(value)"
                : $"{property.Descriptor}(subject, {property.ValueParameter}: value)";
            string argument = subject.SupportsNullableReferenceTypes && property.Kind.Type.IsNullable ? "object?" : "object";
            var methods = new List<Snippet>
            {
                Snippet.From(Configuration.Options, $"internal static {type} Apply({type} subject, {argument} value) => {fallback};"),
            };

            foreach (DynamicSetter setter in setters.Where(candidate => !candidate.IsCatchAll))
            {
                methods.Add(GetSetterOverload(setter, type, property.Descriptor, methods.Count));
            }

            return Snippet.Blank
                .Combine(Configuration.Options, methods.ToArray())
                .Block(Configuration.Options, $"private static class {name}{constraints}");
        }

        private static Snippet GetSetterOverload(DynamicSetter setter, string type, string descriptor, int index)
        {
            string parameters = setter.Generics.ToParameters();
            string constraints = GetConstraints(setter.Generics);
            string declaration = $"internal static {type} Apply{parameters}({type} subject, {setter.ParameterType} value";
            string invocation = $"subject.{descriptor}(value)";

            if (constraints.Length == 0)
            {
                return Snippet.From(Configuration.Options, $"{declaration}) => {invocation};");
            }

            string constraint = $"Constraint{index}{parameters}";

            return Snippet.From(
                Configuration.Options,
                $"internal struct {constraint}{constraints} {{ }}",
                $"{declaration}, {constraint} constraint = default){constraints} => {invocation};");
        }

        private static string GetConstraints(IEnumerable<Generic> parameters)
        {
            IEnumerable<string> clauses = parameters
                .Where(parameter => parameter.Constraints.Count > 0)
                .Select(parameter => $" where {parameter.Name} : {string.Join(", ", parameter.Constraints)}");

            return string.Concat(clauses);
        }
    }
}