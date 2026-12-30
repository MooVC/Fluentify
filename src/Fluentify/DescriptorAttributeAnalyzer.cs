namespace Fluentify
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.Linq;
    using System.Threading;
    using Fluentify.Semantics;
    using Fluentify.Syntax;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using Microsoft.CodeAnalysis.Diagnostics;
    using static Fluentify.DescriptorAttributeAnalyzer_Resources;
    using static Fluentify.DescriptorAttributeGenerator;

    /// <summary>
    /// Analyzes usage of the DescriptorAttribute to ensure the value specified is suitable for use as a method name.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class DescriptorAttributeAnalyzer
        : AttributeAnalyzer
    {
        /// <summary>
        /// Facilitates construction of the analyzer.
        /// </summary>
        public DescriptorAttributeAnalyzer()
            : base(Name)
        {
        }

        /// <inheritdoc/>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
            DisregardedRule,
            DuplicateDescriptorRule,
            InvalidCollectionDescriptorRule,
            MissingFluentifyRule,
            RedundantRule,
            ValidNamingRule);

        /// <summary>
        /// Gets the descriptor associated with the disregarded rule (FLTFY02).
        /// </summary>
        /// <value>
        /// The descriptor associated with the disregarded rule (FLTFY02).
        /// </value>
        internal static DiagnosticDescriptor DisregardedRule { get; } = new DiagnosticDescriptor(
            "FLTFY02",
            GetResourceString(nameof(DisregardedRuleTitle)),
            GetResourceString(nameof(DisregardedRuleMessageFormat)),
            "Usage",
            DiagnosticSeverity.Info,
            isEnabledByDefault: true,
            description: GetResourceString(nameof(DisregardedRuleDescription)),
            helpLinkUri: GetHelpLinkUri("FLTFY02"));

        /// <summary>
        /// Gets the descriptor associated with the duplicate descriptor rule (FLTFY13).
        /// </summary>
        /// <value>
        /// The descriptor associated with the duplicate descriptor rule (FLTFY13).
        /// </value>
        internal static DiagnosticDescriptor DuplicateDescriptorRule { get; } = new DiagnosticDescriptor(
            "FLTFY13",
            GetResourceString(nameof(DuplicateDescriptorRuleTitle)),
            GetResourceString(nameof(DuplicateDescriptorRuleMessageFormat)),
            "Usage",
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: GetResourceString(nameof(DuplicateDescriptorRuleDescription)),
            helpLinkUri: GetHelpLinkUri("FLTFY13"));

        /// <summary>
        /// Gets the diagnostic for invalid or conflicting collection descriptors (FLTFY20).
        /// </summary>
        internal static DiagnosticDescriptor InvalidCollectionDescriptorRule { get; } = new DiagnosticDescriptor(
            "FLTFY20",
            GetResourceString(nameof(InvalidCollectionDescriptorRuleTitle)),
            GetResourceString(nameof(InvalidCollectionDescriptorRuleMessageFormat)),
            "Usage",
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: GetResourceString(nameof(InvalidCollectionDescriptorRuleDescription)),
            helpLinkUri: GetHelpLinkUri("FLTFY20"));

        /// <summary>
        /// Gets the descriptor associated with the missing fluentify rule (FLTFY03).
        /// </summary>
        /// <value>
        /// The descriptor associated with the missing fluentify rule (FLTFY03).
        /// </value>
        internal static DiagnosticDescriptor MissingFluentifyRule { get; } = new DiagnosticDescriptor(
            "FLTFY03",
            GetResourceString(nameof(MissingFluentifyRuleTitle)),
            GetResourceString(nameof(MissingFluentifyRuleMessageFormat)),
            "Usage",
            DiagnosticSeverity.Info,
            isEnabledByDefault: true,
            description: GetResourceString(nameof(MissingFluentifyRuleDescription)),
            helpLinkUri: GetHelpLinkUri("FLTFY03"));

        /// <summary>
        /// Gets the descriptor associated with the naming rule (FLTFY04).
        /// </summary>
        /// <value>
        /// The descriptor associated with the naming rule (FLTFY04).
        /// </value>
        internal static DiagnosticDescriptor ValidNamingRule { get; } = new DiagnosticDescriptor(
            "FLTFY04",
            GetResourceString(nameof(ValidNamingRuleTitle)),
            GetResourceString(nameof(ValidNamingRuleMessageFormat)),
            "Naming",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: GetResourceString(nameof(ValidNamingRuleDescription)),
            helpLinkUri: GetHelpLinkUri("FLTFY04"));

        /// <summary>
        /// Gets the descriptor associated with the redundant rule (FLTFY07).
        /// </summary>
        /// <value>
        /// The descriptor associated with the redundant rule (FLTFY07).
        /// </value>
        internal static DiagnosticDescriptor RedundantRule { get; } = new DiagnosticDescriptor(
            "FLTFY07",
            GetResourceString(nameof(RedundantRuleTitle)),
            GetResourceString(nameof(RedundantRuleMessageFormat)),
            "Usage",
            DiagnosticSeverity.Info,
            isEnabledByDefault: true,
            description: GetResourceString(nameof(RedundantRuleDescription)),
            helpLinkUri: GetHelpLinkUri("FLTFY07"));

        /// <inheritdoc/>
        protected override void AnalyzeNode(SyntaxNodeAnalysisContext context, IMethodSymbol symbol, AttributeSyntax syntax)
        {
            if (IsViolatingMissingFluentifyRule(context, syntax, out string member, out string @class, out Location location))
            {
                Raise(context, MissingFluentifyRule, location, member, @class);
            }
            else if (IsViolatingValidNamingRule(context, syntax, out string descriptor, out location))
            {
                Raise(context, ValidNamingRule, location, descriptor);
            }
            else if (IsViolatingDisregardedRule(context, syntax, out location, out string name, out ISymbol property))
            {
                Raise(context, DisregardedRule, location, name);
            }
            else if (IsViolatingDuplicateDescriptorRule(property, syntax, context.CancellationToken, ref descriptor, out location, out string duplicate, out name, out string typeName))
            {
                Raise(context, DuplicateDescriptorRule, location, descriptor, name, duplicate, typeName);
            }
            else if (IsViolatingRedundantRule(property, syntax, ref descriptor, out location, out name))
            {
                Raise(context, RedundantRule, location, descriptor, name);
            }
        }

        /// <inheritdoc/>
        private protected override void RegisterActions(AnalysisContext context)
        {
            base.RegisterActions(context);
            context.RegisterCompilationStartAction(RegisterCollectionAnalysis);
        }

        private static void RegisterCollectionAnalysis(CompilationStartAnalysisContext context)
        {
            var reportedInCompilation = new ConcurrentDictionary<(Location Location, string Property, string Error), byte>();

            context.RegisterSymbolAction(symbol => AnalyzeCollectionDescriptors(symbol, reportedInCompilation), SymbolKind.NamedType);
        }

        private static void AnalyzeCollectionDescriptors(
            SymbolAnalysisContext context,
            ConcurrentDictionary<(Location Location, string Property, string Error), byte> reportedInCompilation)
        {
            var subject = (INamedTypeSymbol)context.Symbol;
            bool shouldAnalyzeDescriptors = subject.TypeKind == TypeKind.Class
                && subject.HasFluentify()
                && HasDeclaredOrInheritedCollectionDescriptors(subject, context.CancellationToken);

            if (!shouldAnalyzeDescriptors)
            {
                return;
            }

            _ = subject.GetAllProperties(
                context.Compilation,
                context.CancellationToken,
                reportInvalidCollectionDescriptor: ReportOncePerDeclaration);

            void ReportOncePerDeclaration(Location location, string property, string error)
            {
                if (reportedInCompilation.TryAdd((location, property, error), 0))
                {
                    var diagnostic = Diagnostic.Create(InvalidCollectionDescriptorRule, location, property, error);

                    context.ReportDiagnostic(diagnostic);
                }
            }
        }

        private static IEnumerable<IPropertySymbol> GetProperties(INamedTypeSymbol subject)
        {
            var names = new HashSet<string>();

            for (INamedTypeSymbol type = subject; type != default; type = type.BaseType)
            {
                IEnumerable<IPropertySymbol> properties = type
                    .GetMembers()
                    .OfType<IPropertySymbol>()
                    .Where(property => names.Add(property.Name));

                foreach (IPropertySymbol property in properties)
                {
                    yield return property;
                }
            }
        }

        private static bool IsEarlierDescriptor(
            IPropertySymbol candidate,
            INamedTypeSymbol subject,
            AttributeSyntax syntax,
            string descriptor,
            CancellationToken cancellationToken)
        {
            ISymbol[] sources = candidate
                .GetAttributeSources(subject, cancellationToken)
                .ToArray();

            if (sources.Any(source => source.HasIgnore()))
            {
                return false;
            }

            ISymbol declaration = sources.FirstOrDefault(source => source.HasAttribute(Name));

            if (declaration == default)
            {
                return candidate.GetDefaultDescriptor() == descriptor;
            }

            AttributeData attribute = declaration.GetAttribute(Name);
            bool declaredEarlier = !SymbolEqualityComparer.Default.Equals(declaration.ContainingType, subject)
                || attribute.ApplicationSyntaxReference?.Span.Start < syntax.SpanStart;

            return declaredEarlier && candidate.GetDescriptor(attribute) == descriptor;
        }

        private static bool IsViolatingDuplicateDescriptorRule(
            ISymbol member,
            AttributeSyntax syntax,
            CancellationToken cancellationToken,
            ref string descriptor,
            out Location location,
            out string duplicate,
            out string name,
            out string @class)
        {
            location = Location.None;
            duplicate = string.Empty;
            name = string.Empty;
            @class = string.Empty;

            if (!(member?.ContainingType is INamedTypeSymbol type))
            {
                return false;
            }

            IPropertySymbol[] properties = GetProperties(type)
                .ToArray();
            IPropertySymbol property = properties.FirstOrDefault(candidate => candidate.Name == member.Name);

            if (property == default)
            {
                return false;
            }

            AttributeData attribute = property.GetDescriptorAttribute(type, cancellationToken);

            if (attribute?.ApplicationSyntaxReference?.Span != syntax.Span)
            {
                return false;
            }

            descriptor = property.GetDescriptor(attribute) ?? string.Empty;
            string match = descriptor;
            IPropertySymbol conflicting = properties
                .Where(candidate => candidate.Name != property.Name && candidate.IsMutable())
                .FirstOrDefault(candidate => IsEarlierDescriptor(candidate, type, syntax, match, cancellationToken));

            if (conflicting == default)
            {
                return false;
            }

            location = syntax.GetLocation();
            duplicate = conflicting.Name;
            name = property.Name;
            @class = type.Name;

            return true;
        }

        private static bool IsViolatingRedundantRule(ISymbol property, AttributeSyntax syntax, ref string descriptor, out Location location, out string name)
        {
            bool specifiesCollectionUpdates = syntax.ArgumentList?.Arguments.Any(argument => argument.NameEquals != default) == true;

            if (!specifiesCollectionUpdates && property != default && IsSelfDescribing(property, ref descriptor))
            {
                location = syntax.GetLocation();
                name = property.Name;

                return true;
            }

            location = Location.None;
            name = string.Empty;

            return false;
        }

        private static LocalizableResourceString GetResourceString(string name)
        {
            return new LocalizableResourceString(name, ResourceManager, typeof(DescriptorAttributeAnalyzer_Resources));
        }

        private static bool HasDeclaredOrInheritedCollectionDescriptors(INamedTypeSymbol type, CancellationToken cancellationToken)
        {
            return GetProperties(type)
                .Any(property => property.GetDescriptorAttribute(type, cancellationToken)?.NamedArguments.IsEmpty == false);
        }

        private static bool HasDescriptor(AttributeArgumentSyntax argument, SyntaxNodeAnalysisContext context, out string descriptor)
        {
            Optional<object> constant = context
                .SemanticModel
                .GetConstantValue(argument.Expression, cancellationToken: context.CancellationToken);

            if (!constant.HasValue || !(constant.Value is string value))
            {
                descriptor = string.Empty;

                return false;
            }

            descriptor = value;

            return true;
        }

        private static bool IsSelfDescribing(ISymbol symbol, ref string descriptor)
        {
            string @default = symbol.GetDefaultDescriptor();

            if (string.IsNullOrEmpty(descriptor))
            {
                descriptor = symbol.Name;
            }

            return string.Equals(@default, descriptor, StringComparison.Ordinal);
        }

        private static bool IsViolatingDisregardedRule(
            SyntaxNodeAnalysisContext context,
            AttributeSyntax syntax,
            out Location location,
            out string name,
            out ISymbol property)
        {
            property = syntax.GetParent<ParameterSyntax>(context)
                ?? syntax.GetParent<PropertyDeclarationSyntax>(context);

            if (property is null || !property.HasIgnore())
            {
                location = Location.None;
                name = string.Empty;

                return false;
            }

            location = syntax.GetLocation();
            name = property.Name;

            return true;
        }

        private static bool IsViolatingValidNamingRule(SyntaxNodeAnalysisContext context, AttributeSyntax syntax, out string descriptor, out Location location)
        {
            descriptor = string.Empty;
            location = Location.None;

            if (syntax.ArgumentList is null)
            {
                return false;
            }

            AttributeArgumentSyntax argument = syntax.ArgumentList.Arguments.FirstOrDefault(candidate => candidate.NameEquals == default);

            if (argument is null)
            {
                return false;
            }

            if (HasDescriptor(argument, context, out descriptor) && Pattern.IsMatch(descriptor))
            {
                return false;
            }

            location = argument.GetLocation();

            return true;
        }
    }
}