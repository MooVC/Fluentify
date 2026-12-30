namespace Fluentify.Syntax
{
    using System;
    using Fluentify.Model;
    using MooVC.Syntax;

    internal static partial class PropertyExtensions
    {
        private static Snippet GetCollectionUpdateBody(this Property property, Subject subject, Func<Property, string> scalar, Snippet guard, bool replace)
        {
            if (replace)
            {
                var valuesGuard = Snippet.From(Configuration.Options, GetParameterNullCheck("values", "values"));
                guard = Snippet.Empty.Combine(Configuration.Options, guard, valuesGuard);
            }

            string element = property.Kind.Member.ToString(subject.SupportsNullableReferenceTypes);
            Snippet initialization = property.Kind.Pattern == Pattern.Collection
                ? InitializeCollection(property, element, replace)
                : InitializeSequence(property, element, replace);

            var assignment = Snippet.From(Configuration.Options, scalar(property));

            return Snippet.Blank.Combine(Configuration.Options, guard, initialization, assignment);
        }

        private static bool IsMutableSet(string type)
        {
            return type.StartsWith("global::System.Collections.Generic.HashSet<", StringComparison.Ordinal)
                || type.StartsWith("global::System.Collections.Generic.SortedSet<", StringComparison.Ordinal);
        }

        private static Snippet InitializeCollection(Property property, string element, bool replace)
        {
            string type = property.Kind.Type.Name;

            if (IsMutableSet(type))
            {
                string comparer = $"subject.{property.Identifier}?.Comparer";
                string arguments = replace ? $"values, {comparer}" : comparer;

                return Snippet.From(Configuration.Options, $"var value = new {type}({arguments});");
            }

            if (type.StartsWith("global::System.Collections.Generic.List<", StringComparison.Ordinal))
            {
                string arguments = replace ? "values" : string.Empty;

                return Snippet.From(Configuration.Options, $"var value = new {type}({arguments});");
            }

            return InitializeCustomCollection(type, element, replace);
        }

        private static Snippet InitializeCustomCollection(string type, string element, bool replace)
        {
            var createEmptyCollection = Snippet.From(
                Configuration.Options,
                $"var value = new {type}();",
                $"global::System.Collections.Generic.ICollection<{element}> collection = value;",
                "collection.Clear();");

            if (!replace)
            {
                return createEmptyCollection;
            }

            Snippet addReplacementValues = Snippet
                .From(Configuration.Options, "collection.Add(element);")
                .Block(Configuration.Options, "foreach (var element in values)");

            return Snippet.Blank.Combine(Configuration.Options, createEmptyCollection, addReplacementValues);
        }

        private static Snippet InitializeSequence(Property property, string element, bool replace)
        {
            string expression = Initialization.GetCollectionValue(property, element, replace);

            return Snippet.From(Configuration.Options, $"var value = {expression};");
        }
    }
}