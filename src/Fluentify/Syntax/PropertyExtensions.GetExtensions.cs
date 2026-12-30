namespace Fluentify.Syntax
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Fluentify.Syntax.PropertyExtensions_Resources;
    using Attribute = MooVC.Syntax.CSharp.Attribute;
    using Property = Fluentify.Model.Property;
    using Type = Fluentify.Model.Type;

    /// <summary>
    /// Provides extensions relating to <see cref="Property"/>.
    /// </summary>
    internal static partial class PropertyExtensions
    {
        private static readonly Attribute _namedValue = (Symbol)(Name: "NamedValueAttribute", Qualifier: "Fluentify.Internal");

        /// <summary>
        /// Gets the source code for the fluent overloads associated with a property.
        /// </summary>
        /// <param name="property">The property to extend.</param>
        /// <param name="subject">The subject to which the property belongs.</param>
        /// <param name="scalar">The function that renders the property assignment.</param>
        /// <returns>The extension source, or an empty snippet when no overloads were generated.</returns>
        public static Snippet GetExtensions(this Property property, Subject subject, Func<Property, string> scalar)
        {
            _ = property.MustNotBeNull(message: GetExtensionsPropertyRequired);
            _ = subject.MustNotBeNull(message: GetExtensionsSubjectRequired);
            _ = scalar.MustNotBeNull(message: GetExtensionsScalarRequired);

            bool supportsNullableReferenceTypes = subject.SupportsNullableReferenceTypes;
            Kind kind = property.Kind;
            Type type = kind.Pattern == Pattern.Scalar ? kind.Type : kind.Member;
            var value = kind.Type.ToSymbol(supportsNullableReferenceTypes);
            var member = type.ToSymbol(supportsNullableReferenceTypes);
            Parameter builder = GetBuilderParameter(member);

            Parameter values = GetValuesParameter(kind, supportsNullableReferenceTypes);

            Parameter instance = Parameter.Undefined
                .Named("Instance")
                .OfType(member);

            Method method = CreateUpdateMethod(subject, property);
            var subjectGuard = Snippet.From(Configuration.Options, GetParameterNullCheck("subject", "subject"));
            var methods = new List<Method>();
            string assignment = property.GetBuilderAssignment(subject, type);

            AddMethod(method, property.GetArrayExtensionMethodBody(scalar), values);
            AddMethod(method, property.GetCollectionExtensionMethodBody(scalar), values);
            AddMethod(method, property.GetDelegateAndValuesExtensionMethodBody(type), builder, values);
            AddMethod(method, property.GetDelegateAndInstanceExtensionMethodBody(type, assignment), instance, builder);
            AddMethod(method, property.GetDelegateExtensionMethodBody(type, assignment), builder);
            AddMethod(method, property.GetEnumerableExtensionMethodBody(scalar), values);

            Method setter = property.SupportsValueUpdate ? method : method.WithScope(Scopes.Private);

            AddMethod(
                setter,
                property.GetScalarExtensionMethodBody(scalar),
                Parameter.Undefined
                    .Named(property.ValueParameter)
                    .OfType(value));

            IEnumerable<Method> updates = kind.Dictionary == default
                ? property.GetCollectionUpdates(subject, scalar, method, values, subjectGuard)
                : property.GetDictionaryExtensions(subject, method, values, subjectGuard);

            methods.AddRange(updates);

            foreach (Shortcut shortcut in property.Shortcuts)
            {
                methods.Add(CreateShortcut(subject, property, method, shortcut, subjectGuard));
            }

            return property.GetExtensionSource(subject, methods);

            void AddMethod(Method overload, string body, params Parameter[] parameters)
            {
                if (body != default)
                {
                    methods.Add(overload
                        .Accepts(parameters)
                        .WithBody(BuildBody(subjectGuard, body)));
                }
            }
        }

        private static Snippet BuildBody(Snippet subjectGuard, string body)
        {
            Snippet separator = StartsWithParameterNullGuard(body) ? Snippet.Empty : Snippet.Blank;

            return separator.Combine(Configuration.Options, subjectGuard, Snippet.From(Configuration.Options, body.TrimEnd()));
        }

        private static Method CreateShortcut(Subject subject, Property property, Method method, Shortcut shortcut, Snippet subjectGuard)
        {
            string update = $"{property.Descriptor}(subject, {property.ValueParameter}: {shortcut.Expression})";
            Scopes scope = GetScope(subject, property);
            method = method.Named(subject.GetExtensionDeclaration(shortcut.Name));

            if (shortcut.Parameters.Count != 0)
            {
                return CreateCollectionShortcut(subject, property, method, shortcut, subjectGuard);
            }

            if (shortcut.Configure is string name)
            {
                Property target = subject.Properties.First(candidate => candidate.Name == name);
                var member = target.Kind.Type.ToSymbol(subject.SupportsNullableReferenceTypes);
                method = method.Accepts(GetBuilderParameter(member));
                scope = scope == Scopes.Internal ? scope : GetScope(subject, target);
                var builderGuard = Snippet.From(Configuration.Options, GetParameterNullCheck("builder", "builder"));
                subjectGuard = Snippet.Empty.Combine(Configuration.Options, subjectGuard, builderGuard);
                update = $"{target.Descriptor}({update}, builder: builder)";
            }

            method = method
                .WithScope(scope)
                .WithBody(BuildBody(subjectGuard, $"return {update};"));

            return shortcut.IsNamedValue ? method.AttributedWith(_namedValue) : method;
        }

        private static Method CreateUpdateMethod(Subject subject, Property property)
        {
            Parameter subjectParameter = Parameter.Undefined
                .Named("Subject")
                .OfType(subject.Type.ToSymbol(subject.SupportsNullableReferenceTypes))
                .WithModifier(Parameter.Modes.This);

            Scopes scope = GetScope(subject, property);

            return Method.Undefined
                .Named(subject.GetExtensionDeclaration(property.Descriptor))
                .WithExtensibility(Modifiers.Static)
                .WithScope(property.IsHidden ? Scopes.Internal : scope)
                .Accepts(subjectParameter)
                .Returns(Result.Void.OfType(subjectParameter.Type));
        }

        private static Parameter GetBuilderParameter(Symbol member)
        {
            Symbol function = (Name: "Func", Qualifier: "System");

            return Parameter.Undefined
                .Named("Builder")
                .OfType(function.WithArguments(member, member));
        }

        private static IEnumerable<Method> GetCollectionUpdates(
            this Property property,
            Subject subject,
            Func<Property, string> scalar,
            Method method,
            Parameter values,
            Snippet subjectGuard)
        {
            if (property.ReplaceDescriptor is string replace)
            {
                yield return method
                    .Named(subject.GetExtensionDeclaration(replace))
                    .Accepts(values)
                    .WithBody(property.GetCollectionUpdateBody(subject, scalar, subjectGuard, replace: true));
            }

            if (property.ClearDescriptor is string clear)
            {
                yield return method
                    .Named(subject.GetExtensionDeclaration(clear))
                    .WithBody(property.GetCollectionUpdateBody(subject, scalar, subjectGuard, replace: false));
            }
        }

        private static Scopes GetScope(Subject subject, Property property)
        {
            bool isPublic = subject.Accessibility >= Accessibility.Public && property.Accessibility >= Accessibility.Public;

            return isPublic ? Scopes.Public : Scopes.Internal;
        }

        private static Parameter GetValuesParameter(Kind kind, bool supportsNullableReferenceTypes)
        {
            string entry = kind.Dictionary?.EntryType ?? kind.Member.ToString(supportsNullableReferenceTypes);
            bool acceptsValues = kind.Pattern != Pattern.Scalar || kind.Dictionary != default;
            string valuesType = kind.NestedArrayType ?? $"{entry}[]";
            Symbol array = acceptsValues ? valuesType.ToTypeSymbol() : Symbol.Undefined;

            return Parameter.Undefined
                .Named("Values")
                .OfType(array)
                .WithModifier(Parameter.Modes.Params);
        }

        private static bool StartsWithParameterNullGuard(string body)
        {
            return body.StartsWith(GetParameterNullCheck("builder", "builder"), StringComparison.Ordinal)
                || body.StartsWith(GetParameterNullCheck("values", "values"), StringComparison.Ordinal);
        }
    }
}