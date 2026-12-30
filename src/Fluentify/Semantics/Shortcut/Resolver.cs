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
        private readonly ParameterBinder _parameters;
        private readonly Action<Diagnostic> _reportDiagnostic;
        private readonly Action<Location, string, string> _reportInvalidCollectionDescriptor;
        private readonly INamedTypeSymbol _subject;
        private readonly ValueBinder _values;

        internal Resolver(
            INamedTypeSymbol subject,
            Compilation compilation,
            Action<Diagnostic> reportDiagnostic,
            CancellationToken cancellationToken,
            Action<Location, string, string> reportInvalidCollectionDescriptor = default)
        {
            _cancellationToken = cancellationToken;
            _compilation = compilation;
            _members = new Members(subject, compilation, cancellationToken);
            _parameters = new ParameterBinder(compilation, cancellationToken);
            _reportDiagnostic = reportDiagnostic;
            _reportInvalidCollectionDescriptor = reportInvalidCollectionDescriptor;
            _subject = subject;
            _values = new ValueBinder(compilation, cancellationToken);
        }

        internal void ReportUnsupportedProperty(IPropertySymbol property)
        {
            _ = ResolvePropertyShortcuts(property, default);
            BindCollectionDescriptors(property, default);
        }

        internal void Resolve(IReadOnlyList<(IPropertySymbol Symbol, Property Property)> properties)
        {
            (IPropertySymbol Symbol, Property Property)[] includedProperties = properties
                .Where(entry => !entry.Property.IsIgnored)
                .ToArray();

            foreach ((IPropertySymbol symbol, Property property) in includedProperties)
            {
                _members.RegisterProperty(symbol, property);
            }

            foreach ((IPropertySymbol symbol, Property property) in includedProperties)
            {
                property.Shortcuts = ResolvePropertyShortcuts(symbol, property);
            }

            foreach ((IPropertySymbol symbol, Property property) in includedProperties)
            {
                BindCollectionDescriptors(symbol, property);
            }
        }

        private static bool RequiresParameterBinding(Declaration declaration, Property property)
        {
            bool targetsCollection = property != default && property.Kind.Pattern != Pattern.Scalar;

            return declaration.SpecifiesParameters || (targetsCollection && declaration.OmitsValue);
        }

        private Location GetLocation(AttributeData attribute)
        {
            SyntaxReference reference = attribute.ApplicationSyntaxReference;

            return reference != default && _compilation.ContainsSyntaxTree(reference.SyntaxTree)
                ? reference
                    .GetSyntax(_cancellationToken)
                    .GetLocation()
                : _subject.Locations.FirstOrDefault();
        }

        private void Report(AttributeData attribute, DiagnosticDescriptor rule, params object[] arguments)
        {
            _reportDiagnostic?.Invoke(Diagnostic.Create(rule, GetLocation(attribute), arguments));
        }

        private IReadOnlyList<ShortcutModel> ResolvePropertyShortcuts(IPropertySymbol property, Property model)
        {
            List<ShortcutModel> shortcuts = default;

            foreach (Declaration declaration in Declaration.Find(_subject, property, _compilation, _cancellationToken))
            {
                if (ResolveShortcut(property, declaration, model) is ShortcutModel shortcut)
                {
                    shortcuts = shortcuts ?? new List<ShortcutModel>();
                    shortcuts.Add(shortcut);
                }
            }

            return (IReadOnlyList<ShortcutModel>)shortcuts ?? Array.Empty<ShortcutModel>();
        }

        private ShortcutModel ResolveCollectionShortcut(IPropertySymbol property, Declaration declaration, Property model)
        {
            bool isBound = _parameters.TryBind(
                declaration,
                property,
                model,
                out (ShortcutModel Shortcut, ITypeSymbol[] Types) binding,
                out string error);

            if (!isBound)
            {
                Report(declaration.Attribute, _invalid, property.Name, error);

                return default;
            }

            if (!_members.TryReserveParameters(declaration.Name, binding.Types))
            {
                Report(declaration.Attribute, Members.ConflictRule, declaration.Name, _subject.Name);

                return default;
            }

            return binding.Shortcut;
        }

        private void BindCollectionDescriptors(IPropertySymbol symbol, Property property)
        {
            if (property != default && !property.HasCollectionOptions)
            {
                return;
            }

            AttributeData attribute = symbol.GetDescriptorAttribute(_subject, _cancellationToken);

            if (attribute == default || attribute.NamedArguments.IsEmpty)
            {
                return;
            }

            string error = CollectionDescriptors.Bind(attribute, symbol, property, _members, _compilation, _cancellationToken);

            if (error != default)
            {
                _reportInvalidCollectionDescriptor?.Invoke(GetLocation(attribute), symbol.Name, error);
            }
        }

        private ShortcutModel ResolveShortcut(IPropertySymbol property, Declaration declaration, Property model)
        {
            if (declaration.NameError is string nameError)
            {
                return Invalid(nameError);
            }

            if (RequiresParameterBinding(declaration, model))
            {
                return ResolveCollectionShortcut(property, declaration, model);
            }

            if (model?.Kind.Pattern != Pattern.Scalar)
            {
                return Invalid(ScalarRequired);
            }

            bool isBound = _values.TryBind(
                declaration,
                property,
                model,
                out (string Expression, bool IsNamedValue) binding,
                out string error);

            if (!isBound)
            {
                return Invalid(error);
            }

            if (!_members.TryGetConfigurationTargetType(property, declaration, out ITypeSymbol target, out error))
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