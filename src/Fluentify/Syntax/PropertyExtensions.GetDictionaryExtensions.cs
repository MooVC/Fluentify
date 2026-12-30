namespace Fluentify.Syntax
{
    using System.Collections.Generic;
    using System.Linq;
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
            var names = new DictionaryIdentifiers(subject);
            Parameter key = Parameter.Undefined
                .Named(names.Key)
                .OfType(dictionary.KeyType.ToTypeSymbol());

            if (property.Kind.Pattern == Pattern.Collection)
            {
                yield return method
                    .Accepts(values)
                    .WithBody(property.GetDictionaryBody(subjectGuard, names, DictionaryOperation.Append));
            }

            if (property.SetDescriptor is string set)
            {
                Parameter value = Parameter.Undefined
                    .Named("Value")
                    .OfType(dictionary.ValueType.ToTypeSymbol());

                yield return method
                    .Named(subject.GetExtensionDeclaration(set))
                    .Accepts(key, value)
                    .WithBody(property.GetDictionaryBody(subjectGuard, names, DictionaryOperation.Set));
            }

            if (property.RemoveDescriptor is string remove)
            {
                yield return method
                    .Named(subject.GetExtensionDeclaration(remove))
                    .Accepts(key)
                    .WithBody(property.GetDictionaryBody(subjectGuard, names, DictionaryOperation.Remove));
            }

            if (property.ReplaceDescriptor is string replace)
            {
                yield return method
                    .Named(subject.GetExtensionDeclaration(replace))
                    .Accepts(values)
                    .WithBody(property.GetDictionaryBody(subjectGuard, names, DictionaryOperation.Replace));
            }

            if (property.ClearDescriptor is string clear)
            {
                yield return method
                    .Named(subject.GetExtensionDeclaration(clear))
                    .WithBody(property.GetDictionaryBody(subjectGuard, names, DictionaryOperation.Clear));
            }
        }

        private static Snippet GetDictionaryBody(this Property property, Snippet subjectGuard, DictionaryIdentifiers names, DictionaryOperation operation)
        {
            DictionaryType dictionary = property.Kind.Dictionary;
            Snippet guards = GetDictionaryGuards(dictionary, subjectGuard, names.Key, operation);
            Snippet update = dictionary.IsImmutable
                ? UpdateImmutableDictionary(property, names, operation)
                : UpdateMutableDictionary(property, names, operation);
            var assignment = Snippet.From(Configuration.Options, $"return {property.Descriptor}(subject, value: {names.Updated});");

            return Snippet.Blank.Combine(Configuration.Options, guards, update, assignment);
        }

        private static Snippet GetDictionaryGuards(DictionaryType dictionary, Snippet subjectGuard, string key, DictionaryOperation operation)
        {
            var guards = new List<Snippet> { subjectGuard };
            bool usesKey = operation == DictionaryOperation.Set || operation == DictionaryOperation.Remove;

            if (usesKey && dictionary.RequiresKeyGuard)
            {
                guards.Add(Snippet.From(Configuration.Options, GetParameterNullCheck(key, key)));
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

        private static Snippet UpdateImmutableDictionary(Property property, DictionaryIdentifiers names, DictionaryOperation operation)
        {
            string current = $"var {names.Current} = subject.{property.Name} ?? {property.Kind.Dictionary.EmptyExpression};";
            string update = $"var {names.Updated} = {names.Current}";

            switch (operation)
            {
                case DictionaryOperation.Set:
                    return Snippet.From(Configuration.Options, current, $"{update}.SetItem({names.Key}, value);");
                case DictionaryOperation.Remove:
                    return Snippet.From(Configuration.Options, current, $"{update}.Remove({names.Key});");
                case DictionaryOperation.Replace:
                    return Snippet.From(Configuration.Options, current, $"{update}.Clear();", $"{names.Updated} = {names.Updated}.AddRange(values);");
                default:
                    return Snippet.From(Configuration.Options, current, $"{update}.Clear();");
            }
        }

        private static Snippet UpdateMutableDictionary(Property property, DictionaryIdentifiers names, DictionaryOperation operation)
        {
            string type = property.Kind.Dictionary.ConcreteType;
            bool startEmpty = operation == DictionaryOperation.Clear || operation == DictionaryOperation.Replace;
            string comparer = $"{names.Current}.Comparer";
            string arguments = startEmpty ? comparer : $"{names.Current}, {comparer}";
            var copy = Snippet.From(
                Configuration.Options,
                $"var {names.Current} = subject.{property.Name};",
                $"var {names.Updated} = {names.Current} == default ? {property.Kind.Dictionary.EmptyExpression} : new {type}({arguments});");

            switch (operation)
            {
                case DictionaryOperation.Set:
                    var set = Snippet.From(Configuration.Options, $"{names.Updated}[{names.Key}] = value;");

                    return Snippet.Empty.Combine(Configuration.Options, copy, set);
                case DictionaryOperation.Remove:
                    var remove = Snippet.From(Configuration.Options, $"{names.Discard}{names.Updated}.Remove({names.Key});");

                    return Snippet.Empty.Combine(Configuration.Options, copy, remove);
                case DictionaryOperation.Clear:
                    return copy;
                default:
                    Snippet add = Snippet
                        .From(Configuration.Options, $"{names.Updated}.Add({names.Entry}.Key, {names.Entry}.Value);")
                        .Block(Configuration.Options, $"foreach (var {names.Entry} in values)");

                    return Snippet.Blank.Combine(Configuration.Options, copy, add);
            }
        }

        private sealed class DictionaryIdentifiers
        {
            internal DictionaryIdentifiers(Subject subject)
            {
                IEnumerable<string> parameters = subject.Nesting
                    .SelectMany(parent => parent.Generics)
                    .Concat(subject.Generics)
                    .Select(parameter => parameter.Name);
                var reserved = new HashSet<string>(parameters);

                Current = AvailableName(reserved, "current");
                Discard = reserved.Contains("_") ? string.Empty : "_ = ";
                Entry = AvailableName(reserved, "entry");
                Key = AvailableName(reserved, "key");
                Updated = AvailableName(reserved, "updated");
            }

            internal string Current { get; }

            internal string Discard { get; }

            internal string Entry { get; }

            internal string Key { get; }

            internal string Updated { get; }

            private static string AvailableName(HashSet<string> reserved, string name)
            {
                string candidate = name;
                int suffix = 1;

                while (reserved.Contains(candidate))
                {
                    candidate = $"{name}{suffix++}";
                }

                return candidate;
            }
        }
    }
}