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
    using Microsoft.CodeAnalysis.CSharp;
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
            else if (IsViolatingRedundantRule(context, property, syntax, ref descriptor))
            {
                Raise(context, RedundantRule, syntax.GetLocation(), descriptor, property.Name);
            }
        }

        /// <inheritdoc/>
        private protected override void RegisterActions(AnalysisContext context)
        {
            base.RegisterActions(context);
            context.RegisterCompilationStartAction(RegisterDescriptorAnalysis);
        }

        private static void RegisterDescriptorAnalysis(CompilationStartAnalysisContext context)
        {
            var reportedInCompilation = new ConcurrentDictionary<(Location Location, string Property, string Error), byte>();

            context.RegisterSymbolAction(symbol => AnalyzeDescriptors(symbol, reportedInCompilation), SymbolKind.NamedType);
        }

        private static void AnalyzeDescriptors(
            SymbolAnalysisContext context,
            ConcurrentDictionary<(Location Location, string Property, string Error), byte> reportedInCompilation)
        {
            var subject = (INamedTypeSymbol)context.Symbol;

            if (subject.TypeKind != TypeKind.Class || !subject.HasFluentify())
            {
                return;
            }

            AnalyzeDuplicateDescriptors(subject, context);

            if (!HasDeclaredOrInheritedCollectionDescriptors(subject, context.CancellationToken))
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

        private static void AnalyzeDuplicateDescriptors(INamedTypeSymbol subject, SymbolAnalysisContext context)
        {
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            IEnumerable<DescriptorDeclaration> descriptors = GetDescriptors(subject, context.CancellationToken)
                .OrderByDescending(entry => entry.IsInherited)
                .ThenBy(entry => entry.IsExplicit)
                .ThenBy(entry => entry.Location.SourceSpan.Start);

            foreach (DescriptorDeclaration entry in descriptors)
            {
                if (names.TryGetValue(entry.Descriptor, out string duplicate))
                {
                    var diagnostic = Diagnostic.Create(DuplicateDescriptorRule, entry.Location, entry.Descriptor, entry.Property, duplicate, subject.Name);

                    context.ReportDiagnostic(diagnostic);
                }
                else
                {
                    names.Add(entry.Descriptor, entry.Property);
                }
            }
        }

        private static IEnumerable<DescriptorDeclaration> GetDescriptors(
            INamedTypeSymbol subject,
            CancellationToken cancellationToken)
        {
            IEnumerable<IPropertySymbol> mutable = subject
                .GetVisibleProperties()
                .Where(property => property.IsMutable());

            foreach (IPropertySymbol property in mutable)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ISymbol[] sources = property
                    .GetAttributeSources(subject, cancellationToken)
                    .ToArray();

                if (sources.Any(source => source.HasIgnore()))
                {
                    continue;
                }

                ISymbol owner = sources.FirstOrDefault(source => source.HasAttribute(Name)) ?? property;

                yield return new DescriptorDeclaration(property, owner, subject, cancellationToken);
            }
        }

        private static bool IsViolatingRedundantRule(
            SyntaxNodeAnalysisContext context,
            ISymbol member,
            AttributeSyntax syntax,
            ref string descriptor)
        {
            bool specifiesCollectionUpdates = syntax.ArgumentList?.Arguments.Any(argument => argument.NameEquals != default) == true;

            if (member == default || specifiesCollectionUpdates || !IsSelfDescribing(member, ref descriptor))
            {
                return false;
            }

            return CanRemoveDescriptor(context, member, syntax, descriptor);
        }

        private static bool CanRemoveDescriptor(SyntaxNodeAnalysisContext context, ISymbol member, AttributeSyntax syntax, string descriptor)
        {
            INamedTypeSymbol subject = member.ContainingType;
            IPropertySymbol property = member as IPropertySymbol ?? subject
                .GetVisibleProperties()
                .FirstOrDefault(candidate => candidate.Name == member.Name);

            if (property == default || (!subject.IsSealed && CanSpecializeAsBoolean(property.Type, context.Compilation)))
            {
                return false;
            }

            AttributeData fallback = property
                .GetAttributeSources(subject, context.CancellationToken)
                .Select(source => source.GetAttribute(Name))
                .FirstOrDefault(attribute => attribute != default && !IsSameAttribute(attribute, syntax));

            return fallback == default || (fallback.NamedArguments.IsEmpty && property.GetDescriptor(fallback) == descriptor);
        }

        private static bool CanSpecializeAsBoolean(ITypeSymbol type, Compilation compilation)
        {
            var named = type as INamedTypeSymbol;

            if (named?.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                type = named.TypeArguments[0];
            }

            if (!(type is ITypeParameterSymbol parameter) || parameter.IsReferenceType)
            {
                return false;
            }

            INamedTypeSymbol boolean = compilation.GetSpecialType(SpecialType.System_Boolean);

            return parameter.ConstraintTypes.All(constraint => AllowsBoolean(constraint, boolean, compilation));
        }

        private static bool AllowsBoolean(ITypeSymbol constraint, INamedTypeSymbol boolean, Compilation compilation)
        {
            if (constraint.TypeKind == TypeKind.TypeParameter || constraint.TypeKind == TypeKind.Error)
            {
                return true;
            }

            bool isOpenInterface = constraint is INamedTypeSymbol named
                && named.TypeKind == TypeKind.Interface
                && named.TypeArguments.Any(argument => argument.TypeKind == TypeKind.TypeParameter);

            if (isOpenInterface)
            {
                return boolean.AllInterfaces.Any(contract => SymbolEqualityComparer.Default.Equals(contract.OriginalDefinition, constraint.OriginalDefinition));
            }

            return compilation.ClassifyConversion(boolean, constraint).IsImplicit;
        }

        private static bool IsSameAttribute(AttributeData attribute, AttributeSyntax syntax)
        {
            SyntaxReference reference = attribute.ApplicationSyntaxReference;

            return reference?.SyntaxTree == syntax.SyntaxTree && reference.Span == syntax.Span;
        }

        private static LocalizableResourceString GetResourceString(string name)
        {
            return new LocalizableResourceString(name, ResourceManager, typeof(DescriptorAttributeAnalyzer_Resources));
        }

        private static bool HasDeclaredOrInheritedCollectionDescriptors(INamedTypeSymbol type, CancellationToken cancellationToken)
        {
            return type
                .GetVisibleProperties()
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

        private sealed class DescriptorDeclaration
        {
            internal DescriptorDeclaration(IPropertySymbol property, ISymbol owner, INamedTypeSymbol subject, CancellationToken cancellationToken)
            {
                AttributeData attribute = owner.GetAttribute(Name);
                Descriptor = property.GetDescriptor(attribute) ?? property.GetDefaultDescriptor();
                IsExplicit = attribute != default;
                IsInherited = !SymbolEqualityComparer.Default.Equals(owner.ContainingType, subject);
                Location = IsInherited
                    ? subject.Locations.First()
                    : attribute?.ApplicationSyntaxReference
                        ?.GetSyntax(cancellationToken)
                        .GetLocation() ?? property.Locations.First();
                Property = property.Name;
            }

            internal string Descriptor { get; }

            internal bool IsExplicit { get; }

            internal bool IsInherited { get; }

            internal Location Location { get; }

            internal string Property { get; }
        }
    }
}