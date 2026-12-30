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
            var names = new DictionaryIdentifiers(subject, property.ValueParameter);
            values = values.Named(names.Values);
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
                    .Named(names.Value)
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
            Snippet guards = GetDictionaryGuards(dictionary, subjectGuard, names, operation);
            Snippet update = dictionary.IsImmutable
                ? UpdateImmutableDictionary(property, names, operation)
                : UpdateMutableDictionary(property, names, operation);
            var assignment = Snippet.From(Configuration.Options, $"return {property.Descriptor}(subject, {names.Value}: {names.Updated});");

            return Snippet.Blank.Combine(Configuration.Options, guards, update, assignment);
        }

        private static Snippet GetDictionaryGuards(DictionaryType dictionary, Snippet subjectGuard, DictionaryIdentifiers names, DictionaryOperation operation)
        {
            var guards = new List<Snippet> { subjectGuard };
            bool usesKey = operation == DictionaryOperation.Set || operation == DictionaryOperation.Remove;

            if (usesKey && dictionary.RequiresKeyGuard)
            {
                guards.Add(Snippet.From(Configuration.Options, GetParameterNullCheck(names.Key, names.Key)));
            }

            if (operation == DictionaryOperation.Set && dictionary.RequiresValueGuard)
            {
                guards.Add(Snippet.From(Configuration.Options, GetParameterNullCheck(names.Value, names.Value)));
            }

            if (operation == DictionaryOperation.Append || operation == DictionaryOperation.Replace)
            {
                guards.Add(Snippet.From(Configuration.Options, GetParameterNullCheck(names.Values, names.Values)));
                AddEntryGuards(guards, dictionary, names);
            }

            return Snippet.Empty.Combine(Configuration.Options, guards.ToArray());
        }

        private static void AddEntryGuards(List<Snippet> guards, DictionaryType dictionary, DictionaryIdentifiers names)
        {
            var checks = new List<string>();

            if (dictionary.RequiresKeyGuard)
            {
                checks.Add(GetParameterNullCheck($"{names.Entry}.Key", names.Values));
            }

            if (dictionary.RequiresValueGuard)
            {
                checks.Add(GetParameterNullCheck($"{names.Entry}.Value", names.Values));
            }

            if (checks.Count > 0)
            {
                Snippet validateEntries = Snippet
                    .From(Configuration.Options, checks.ToArray())
                    .Block(Configuration.Options, $"foreach (var {names.Entry} in {names.Values})");

                guards.Add(validateEntries);
            }
        }

        private static Snippet UpdateImmutableDictionary(Property property, DictionaryIdentifiers names, DictionaryOperation operation)
        {
            string current = $"var {names.Current} = subject.{property.Name} ?? {property.Kind.Dictionary.EmptyExpression};";
            string update = $"var {names.Updated} = {names.Current}";

            switch (operation)
            {
                case DictionaryOperation.Set:
                    return ReplaceImmutableEntry(names, current, update);
                case DictionaryOperation.Remove:
                    return Snippet.From(Configuration.Options, current, $"{update}.Remove({names.Key});");
                case DictionaryOperation.Replace:
                    return Snippet.From(Configuration.Options, current, $"{update}.Clear();", $"{names.Updated} = {names.Updated}.AddRange({names.Values});");
                default:
                    return Snippet.From(Configuration.Options, current, $"{update}.Clear();");
            }
        }

        private static Snippet ReplaceImmutableEntry(DictionaryIdentifiers names, string current, string update)
        {
            Snippet removeExisting = Snippet
                .From(Configuration.Options, $"{names.Current} = {names.Current}.Remove({names.StoredKey});", $"{names.Key} = {names.StoredKey};")
                .Block(Configuration.Options, $"if ({names.Current}.TryGetKey({names.Key}, out var {names.StoredKey}))");
            var add = Snippet.From(Configuration.Options, $"{update}.Add({names.Key}, {names.Value});");

            return Snippet.Blank.Combine(Configuration.Options, Snippet.From(Configuration.Options, current), removeExisting, add);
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
                    var set = Snippet.From(Configuration.Options, $"{names.Updated}[{names.Key}] = {names.Value};");

                    return Snippet.Empty.Combine(Configuration.Options, copy, set);
                case DictionaryOperation.Remove:
                    var remove = Snippet.From(Configuration.Options, $"{names.Discard}{names.Updated}.Remove({names.Key});");

                    return Snippet.Empty.Combine(Configuration.Options, copy, remove);
                case DictionaryOperation.Clear:
                    return copy;
                default:
                    Snippet add = Snippet
                        .From(Configuration.Options, $"{names.Updated}.Add({names.Entry}.Key, {names.Entry}.Value);")
                        .Block(Configuration.Options, $"foreach (var {names.Entry} in {names.Values})");

                    return Snippet.Blank.Combine(Configuration.Options, copy, add);
            }
        }

        private sealed class DictionaryIdentifiers
        {
            internal DictionaryIdentifiers(Subject subject, string value)
            {
                HashSet<string> reserved = GetReservedNames(subject);

                Current = ParameterName.Available(reserved, "current");
                Discard = reserved.Contains("_") ? string.Empty : "_ = ";
                Entry = ParameterName.Available(reserved, "entry");
                Key = ParameterName.Available(reserved, "key");
                StoredKey = ParameterName.Available(reserved, "storedKey");
                Updated = ParameterName.Available(reserved, "updated");
                Value = value;
                Values = ParameterName.Available(reserved, "values");
            }

            internal string Current { get; }

            internal string Discard { get; }

            internal string Entry { get; }

            internal string Key { get; }

            internal string StoredKey { get; }

            internal string Updated { get; }

            internal string Value { get; }

            internal string Values { get; }
        }
    }
}