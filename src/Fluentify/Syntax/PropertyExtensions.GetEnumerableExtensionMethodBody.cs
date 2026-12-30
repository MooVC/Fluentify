namespace Fluentify.Syntax
{
    using System;
    using System.Linq;
    using Fluentify.Model;
    using Light.GuardClauses;

    using static Fluentify.Syntax.PropertyExtensions_Resources;

    internal static partial class PropertyExtensions
    {
        private static string GetEnumerableExtensionMethodBody(this Property property, Func<Property, string> scalar)
        {
            if (property.Kind.Pattern != Pattern.Enumerable)
            {
                return default;
            }

            string body = scalar(property);

            if (body is null)
            {
                return default;
            }

            Kind kind = property.Kind;
            var initialization = Initialization.GetInitialization(kind.Type.Name);

            return string.Format(EnumerableMethodBody, GetParameterNullCheck("values", "values"), initialization.Create(kind, property.Identifier), body);
        }

        internal sealed class Initialization
        {
            private const string CollectionInterface = "global::System.Collections.Generic.ICollection<";
            private const string ImmutableArray = "global::System.Collections.Immutable.ImmutableArray";
            private const string ImmutableHashSet = "global::System.Collections.Immutable.ImmutableHashSet";
            private const string ImmutableList = "global::System.Collections.Immutable.ImmutableList";
            private const string ImmutableSortedSet = "global::System.Collections.Immutable.ImmutableSortedSet";
            private const string ListInterface = "global::System.Collections.Generic.IList<";

            private static readonly Initialization[] _candidates =
            {
                new Initialization(CollectionInterface, ListInitialization, "ToList"),
                new Initialization(ImmutableArray, "AddRange", usesDefaultCheck: true),
                new Initialization(ImmutableHashSet, "Union"),
                new Initialization(ImmutableList, "AddRange"),
                new Initialization(ImmutableSortedSet, "Union"),
                new Initialization(ListInterface, ListInitialization, "ToList"),
            };

            private Initialization(string matchPrefix, string initialization, string merge)
            {
                MatchPrefix = matchPrefix;
                InitializationValue = initialization;
                Merge = merge;
            }

            private Initialization(string immutableTypeName, string method, bool usesDefaultCheck = false)
            {
                MatchPrefix = $"{immutableTypeName}<";
                ImmutableTypeName = immutableTypeName;
                Method = method;
                UsesDefaultCheck = usesDefaultCheck;
            }

            internal static Initialization Sequence { get; } = new Initialization(matchPrefix: string.Empty, initialization: "values", merge: "ToArray");

            private string ImmutableTypeName { get; } = string.Empty;

            private string InitializationValue { get; } = string.Empty;

            private string MatchPrefix { get; }

            private string Merge { get; } = string.Empty;

            private string Method { get; } = string.Empty;

            private bool UsesDefaultCheck { get; }

            public static Initialization GetInitialization(string type)
            {
                _ = type.MustNotBeNull(message: GetInitializationTypeRequired);

                return _candidates.FirstOrDefault(candidate => type.StartsWith(candidate.MatchPrefix, StringComparison.Ordinal)) ?? Sequence;
            }

            public string Create(Kind kind, string propertyName)
            {
                _ = kind.MustNotBeNull(message: CreateKindRequired);
                _ = propertyName.MustNotBeNull(message: CreatePropertyNameRequired);

                if (!string.IsNullOrWhiteSpace(Method))
                {
                    return string.Format(ImmutableEnumerableInitializationBody, kind, ImmutableTypeName, GetSubjectCheck(propertyName), propertyName, Method);
                }

                return string.Format(EnumerableInitializationBody, kind, InitializationValue, propertyName, Merge);
            }

            internal static string GetCollectionValue(Property property, string element, bool replace)
            {
                Initialization initialization = property.Kind.Pattern == Pattern.Array ? Sequence : GetInitialization(property.Kind.Type.Name);

                return initialization.GetValue(property, element, replace);
            }

            private string GetValue(Property property, string element, bool replace)
            {
                string type = property.Kind.Type.Name;

                switch (ImmutableTypeName)
                {
                    case ImmutableArray:
                    case ImmutableList:
                        return replace ? $"{ImmutableTypeName}.CreateRange(values)" : $"{type}.Empty";
                    case ImmutableHashSet:
                    case ImmutableSortedSet:
                        return replace
                            ? $"{ImmutableTypeName}.CreateRange(subject.{property.Identifier}?.KeyComparer, values)"
                            : $"subject.{property.Identifier}?.Clear() ?? {type}.Empty";
                    default:
                        return replace ? $"global::System.Linq.Enumerable.{Merge}(values)" : GetEmptySequence(element);
                }
            }

            private string GetEmptySequence(string element)
            {
                return Merge == "ToList"
                    ? $"new global::System.Collections.Generic.List<{element}>()"
                    : $"global::System.Array.Empty<{element}>()";
            }

            private string GetSubjectCheck(string propertyName)
            {
                if (UsesDefaultCheck)
                {
                    return $"!subject.{propertyName}.IsDefault";
                }

                return $"subject.{propertyName} != null";
            }
        }
    }
}