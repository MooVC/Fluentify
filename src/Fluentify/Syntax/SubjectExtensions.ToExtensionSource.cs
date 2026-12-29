namespace Fluentify.Syntax
{
    using System.Linq;
    using Fluentify.Model;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Fluentify.Syntax.SubjectExtensions_Resources;
    using Accessibility = Microsoft.CodeAnalysis.Accessibility;
    using Attribute = MooVC.Syntax.CSharp.Attribute;

    internal static partial class SubjectExtensions
    {
        private static readonly Attribute _fluentUpdate = (Symbol)(Name: "FluentUpdateAttribute", Qualifier: "Fluentify.Internal");

        public static Snippet ToExtensionSource(this Subject subject, params Method[] methods)
        {
            _ = subject.MustNotBeNull(message: ToExtensionSourceSubjectRequired);
            _ = methods.MustNotBeNull(message: ToExtensionSourceMethodsRequired);

            Scopes scope = subject.Accessibility < Accessibility.Public ? Scopes.Internal : Scopes.Public;

            methods = methods
                .Select(method => method.AttributedWith(_fluentUpdate))
                .ToArray();

            return Class.Undefined
                .Named(subject.GetExtensionClassName())
                .WithScope(scope)
                .IsPartial(true)
                .IsStatic(true)
                .WithMethods(methods)
                .ToSnippet(Configuration.Options);
        }
    }
}