namespace Fluentify.Syntax
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Property = Fluentify.Model.Property;

    internal static partial class PropertyExtensions
    {
        private static Method CreateCollectionShortcut(Subject subject, Property property, Method method, Shortcut shortcut, Snippet subjectGuard)
        {
            Scopes scope = shortcut.Parameters.Any(member => GetScope(subject, member) == Scopes.Internal)
                ? Scopes.Internal
                : GetScope(subject, property);

            var names = new HashSet<string>(StringComparer.Ordinal) { "subject" };

            Parameter[] parameters = shortcut.Parameters
                .Select(member => CreateParameter(member, subject.SupportsNullableReferenceTypes, names))
                .ToArray();

            string[] arguments = parameters
                .Select(parameter => parameter.Name.ToString())
                .ToArray();

            string[] statements = shortcut.Parameters
                .Select((member, index) => member.GetValueNullCheck(arguments[index], arguments[index].TrimStart('@')))
                .Where(statement => statement.Length != 0)
                .ToArray();

            var checks = Snippet.From(Configuration.Options, statements);
            Snippet guard = Snippet.Empty.Combine(Configuration.Options, subjectGuard, checks);
            bool nullable = subject.SupportsNullableReferenceTypes && property.Kind.Member.IsNullable;
            Snippet append = CreateAppend(property, shortcut, arguments, GetItemName(names), nullable);

            return method
                .WithScope(scope)
                .Accepts(parameters)
                .WithBody(Snippet.Blank.Combine(Configuration.Options, guard, append));
        }

        private static Snippet CreateAppend(Property property, Shortcut shortcut, string[] arguments, string item, bool nullable)
        {
            string[] updates = new string[arguments.Length];
            string receiver = nullable ? $"{item}!" : item;

            for (int index = 0; index < arguments.Length; index++)
            {
                string descriptor = shortcut.Parameters[index].Descriptor;
                string prefix = index == arguments.Length - 1 ? "return" : $"{item} =";

                updates[index] = $"{prefix} {shortcut.ElementExtensions}.{descriptor}({receiver}, value: {arguments[index]});";
                receiver = item;
            }

            string element = property.Kind.Member.ToString(nullable);

            return Snippet
                .From(Configuration.Options, updates)
                .Block(Configuration.Options, $"return {property.Descriptor}(subject, builder: ({element} {item}) =>")
                .Append(");");
        }

        private static Parameter CreateParameter(Property member, bool supportsNullableReferenceTypes, HashSet<string> names)
        {
            Parameter parameter = Parameter.Undefined
                .Named(member.Name)
                .OfType(member.Kind.Type.ToSymbol(supportsNullableReferenceTypes));

            int suffix = 1;

            while (!names.Add(parameter.Name.ToString()))
            {
                parameter = parameter.Named($"{member.Name}{suffix++}");
            }

            return parameter;
        }

        private static string GetItemName(HashSet<string> names)
        {
            string name = "item";
            int suffix = 1;

            while (names.Contains(name))
            {
                name = $"item{suffix++}";
            }

            return name;
        }
    }
}