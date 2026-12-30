namespace Fluentify.Syntax
{
    using System.Collections.Generic;
    using Fluentify.Model;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Property = Fluentify.Model.Property;

    internal static partial class PropertyExtensions
    {
        private enum DictionaryOperation
        {
            Append,
            Clear,
            Remove,
            Replace,
            Set,
        }

        private static IEnumerable<Method> GetDictionaryExtensions(
            this Property property,
            Subject subject,
            Method method,
            Parameter values,
            Snippet subjectGuard)
        {
            DictionaryType dictionary = property.Kind.Dictionary;
            Parameter key = Parameter.Undefined
                .Named("Key")
                .OfType(dictionary.KeyType.ToTypeSymbol());

            if (property.Kind.Pattern == Pattern.Collection)
            {
                yield return method
                    .Accepts(values)
                    .WithBody(property.GetDictionaryBody(subjectGuard, DictionaryOperation.Append));
            }

            if (property.SetDescriptor is string set)
            {
                Parameter value = Parameter.Undefined
                    .Named("Value")
                    .OfType(dictionary.ValueType.ToTypeSymbol());

                yield return method
                    .Named(subject.GetExtensionDeclaration(set))
                    .Accepts(key, value)
                    .WithBody(property.GetDictionaryBody(subjectGuard, DictionaryOperation.Set));
            }

            if (property.RemoveDescriptor is string remove)
            {
                yield return method
                    .Named(subject.GetExtensionDeclaration(remove))
                    .Accepts(key)
                    .WithBody(property.GetDictionaryBody(subjectGuard, DictionaryOperation.Remove));
            }

            if (property.ReplaceDescriptor is string replace)
            {
                yield return method
                    .Named(subject.GetExtensionDeclaration(replace))
                    .Accepts(values)
                    .WithBody(property.GetDictionaryBody(subjectGuard, DictionaryOperation.Replace));
            }

            if (property.ClearDescriptor is string clear)
            {
                yield return method
                    .Named(subject.GetExtensionDeclaration(clear))
                    .WithBody(property.GetDictionaryBody(subjectGuard, DictionaryOperation.Clear));
            }
        }

        private static Snippet GetDictionaryBody(this Property property, Snippet subjectGuard, DictionaryOperation operation)
        {
            DictionaryType dictionary = property.Kind.Dictionary;
            Snippet guards = GetDictionaryGuards(dictionary, subjectGuard, operation);
            Snippet update = dictionary.IsImmutable
                ? UpdateImmutableDictionary(property, operation)
                : UpdateMutableDictionary(property, operation);
            var assignment = Snippet.From(Configuration.Options, $"return {property.Descriptor}(subject, value: updated);");

            return Snippet.Blank.Combine(Configuration.Options, guards, update, assignment);
        }

        private static Snippet GetDictionaryGuards(DictionaryType dictionary, Snippet subjectGuard, DictionaryOperation operation)
        {
            var guards = new List<Snippet> { subjectGuard };
            bool usesKey = operation == DictionaryOperation.Set || operation == DictionaryOperation.Remove;

            if (usesKey && dictionary.RequiresKeyGuard)
            {
                guards.Add(Snippet.From(Configuration.Options, GetParameterNullCheck("key", "key")));
            }

            if (operation == DictionaryOperation.Set && dictionary.RequiresValueGuard)
            {
                guards.Add(Snippet.From(Configuration.Options, GetParameterNullCheck("value", "value")));
            }

            if (operation == DictionaryOperation.Append || operation == DictionaryOperation.Replace)
            {
                guards.Add(Snippet.From(Configuration.Options, GetParameterNullCheck("values", "values")));
            }

            return Snippet.Empty.Combine(Configuration.Options, guards.ToArray());
        }

        private static Snippet UpdateImmutableDictionary(Property property, DictionaryOperation operation)
        {
            string current = $"var current = subject.{property.Name} ?? {property.Kind.Dictionary.EmptyExpression};";

            switch (operation)
            {
                case DictionaryOperation.Set:
                    return Snippet.From(Configuration.Options, current, "var updated = current.SetItem(key, value);");
                case DictionaryOperation.Remove:
                    return Snippet.From(Configuration.Options, current, "var updated = current.Remove(key);");
                case DictionaryOperation.Replace:
                    return Snippet.From(Configuration.Options, current, "var updated = current.Clear();", "updated = updated.AddRange(values);");
                default:
                    return Snippet.From(Configuration.Options, current, "var updated = current.Clear();");
            }
        }

        private static Snippet UpdateMutableDictionary(Property property, DictionaryOperation operation)
        {
            string type = property.Kind.Dictionary.ConcreteType;
            bool startEmpty = operation == DictionaryOperation.Clear || operation == DictionaryOperation.Replace;
            string arguments = startEmpty ? "current.Comparer" : "current, current.Comparer";
            var copy = Snippet.From(
                Configuration.Options,
                $"var current = subject.{property.Name};",
                $"var updated = current == default ? {property.Kind.Dictionary.EmptyExpression} : new {type}({arguments});");

            switch (operation)
            {
                case DictionaryOperation.Set:
                    return Snippet.Empty.Combine(Configuration.Options, copy, Snippet.From(Configuration.Options, "updated[key] = value;"));
                case DictionaryOperation.Remove:
                    return Snippet.Empty.Combine(Configuration.Options, copy, Snippet.From(Configuration.Options, "_ = updated.Remove(key);"));
                case DictionaryOperation.Clear:
                    return copy;
                default:
                    Snippet add = Snippet
                        .From(Configuration.Options, "updated.Add(entry.Key, entry.Value);")
                        .Block(Configuration.Options, "foreach (var entry in values)");

                    return Snippet.Blank.Combine(Configuration.Options, copy, add);
            }
        }
    }
}