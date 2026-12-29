namespace Fluentify.Semantics.Shortcut
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;
    using static Fluentify.Semantics.Shortcut.Resolver_Resources;
    using ShortcutModel = Fluentify.Model.Shortcut;

    /// <summary>
    /// Validates shortcut declarations for one subject and reports diagnostics at the offending attribute.
    /// </summary>
    internal sealed class Resolver
    {
        private const string InvalidId = "FLTFY18";

        private static readonly DiagnosticDescriptor _invalid = new DiagnosticDescriptor(
            InvalidId,
            new LocalizableResourceString(nameof(InvalidTitle), ResourceManager, typeof(Resolver_Resources)),
            new LocalizableResourceString(nameof(InvalidMessage), ResourceManager, typeof(Resolver_Resources)),
            "Usage",
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            helpLinkUri: $"https://github.com/MooVC/Fluentify/blob/master/docs/rules/{InvalidId}.md");

        private readonly CancellationToken _cancellationToken;
        private readonly Compilation _compilation;
        private readonly Members _members;
        private readonly Action<Diagnostic> _reportDiagnostic;
        private readonly INamedTypeSymbol _subject;
        private readonly ValueBinder _values;

        internal Resolver(
            INamedTypeSymbol subject,
            Compilation compilation,
            Action<Diagnostic> reportDiagnostic,
            CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;
            _compilation = compilation;
            _members = new Members(subject, compilation);
            _reportDiagnostic = reportDiagnostic;
            _subject = subject;
            _values = new ValueBinder(compilation, cancellationToken);
        }

        internal void ReportUnsupportedProperty(IPropertySymbol property)
        {
            _ = ResolveForProperty(property, isWritableScalar: false);
        }

        internal void Resolve(IReadOnlyList<(IPropertySymbol Symbol, Property Property)> properties)
        {
            // A shortcut can target a later property or conflict with one of its generated overloads.
            foreach ((IPropertySymbol symbol, Property property) in properties)
            {
                if (!property.IsIgnored)
                {
                    _members.Register(symbol, property);
                }
            }

            foreach ((IPropertySymbol symbol, Property property) in properties)
            {
                if (!property.IsIgnored)
                {
                    property.Shortcuts = ResolveForProperty(symbol, property.Kind.Pattern == Pattern.Scalar);
                }
            }
        }

        private void Report(AttributeData attribute, DiagnosticDescriptor rule, params object[] arguments)
        {
            SyntaxReference reference = attribute.ApplicationSyntaxReference;

            Location location = reference != default && _compilation.ContainsSyntaxTree(reference.SyntaxTree)
                ? reference
                    .GetSyntax(_cancellationToken)
                    .GetLocation()
                : _subject.Locations.FirstOrDefault();

            _reportDiagnostic?.Invoke(Diagnostic.Create(rule, location, arguments));
        }

        private IReadOnlyList<ShortcutModel> ResolveForProperty(IPropertySymbol property, bool isWritableScalar)
        {
            List<ShortcutModel> shortcuts = default;

            foreach (Declaration declaration in Declaration.Find(_subject, property, _compilation, _cancellationToken))
            {
                if (ResolveShortcut(property, declaration, isWritableScalar) is ShortcutModel shortcut)
                {
                    if (shortcuts is null)
                    {
                        shortcuts = new List<ShortcutModel>();
                    }

                    shortcuts.Add(shortcut);
                }
            }

            return (IReadOnlyList<ShortcutModel>)shortcuts ?? Array.Empty<ShortcutModel>();
        }

        private ShortcutModel ResolveShortcut(IPropertySymbol property, Declaration declaration, bool isWritableScalar)
        {
            if (declaration.NameError is string nameError)
            {
                return Invalid(nameError);
            }

            if (!isWritableScalar)
            {
                return Invalid(ScalarRequired);
            }

            if (!_values.TryBind(declaration, property.Type, out var binding, out string error))
            {
                return Invalid(error);
            }

            if (!_members.TryGetTargetType(property, declaration.Configure, out ITypeSymbol target, out error))
            {
                return Invalid(error);
            }

            if (!_members.TryReserve(declaration.Name, target))
            {
                Report(declaration.Attribute, Members.ConflictRule, declaration.Name, _subject.Name);

                return default;
            }

            return new ShortcutModel
            {
                Configure = declaration.Configure,
                Expression = binding.Expression,
                IsNamedValue = binding.IsNamedValue,
                Name = declaration.Name,
            };

            ShortcutModel Invalid(string reason)
            {
                Report(declaration.Attribute, _invalid, property.Name, reason);

                return default;
            }
        }
    }
}