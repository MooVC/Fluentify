namespace Fluentify
{
    using System.Collections.Immutable;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using Microsoft.CodeAnalysis.Diagnostics;
    using Microsoft.CodeAnalysis.Operations;
    using static Fluentify.IgnoredReturnValueAnalyzer_Resources;

    /// <summary>
    /// Reports generated fluent updates whose returned instance is discarded.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class IgnoredReturnValueAnalyzer : DiagnosticAnalyzer
    {
        private const string MarkerName = "Fluentify.Internal.FluentUpdateAttribute";
        private const string RuleId = "FLTFY17";

        /// <inheritdoc/>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(IgnoredReturnValueRule);

        internal static DiagnosticDescriptor IgnoredReturnValueRule { get; } = new DiagnosticDescriptor(
            RuleId,
            GetResourceString(nameof(IgnoredReturnValueRuleTitle)),
            GetResourceString(nameof(IgnoredReturnValueRuleMessageFormat)),
            "Usage",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: GetResourceString(nameof(IgnoredReturnValueRuleDescription)),
            helpLinkUri: $"https://github.com/MooVC/Fluentify/blob/master/docs/rules/{RuleId}.md");

        /// <inheritdoc/>
        public override void Initialize(AnalysisContext context)
        {
            _ = context.MustNotBeNull(message: InitializeContextRequired);

            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterOperationAction(AnalyzeStatement, OperationKind.ExpressionStatement);
        }

        private static void AnalyzeStatement(OperationAnalysisContext context)
        {
            // Roslyn also represents expression bodies that return void as implicit expression statements.
            IOperation operation = ((IExpressionStatementOperation)context.Operation).Operation;

            while (operation is IConditionalAccessOperation access)
            {
                operation = access.WhenNotNull;
            }

            // Inspect only the final call. Earlier links in a chain supply a receiver, and explicit discards are assignments.
            if (!(operation is IInvocationOperation invocation) || !(invocation.Syntax is InvocationExpressionSyntax syntax))
            {
                return;
            }

            IMethodSymbol method = invocation.TargetMethod.ReducedFrom ?? invocation.TargetMethod;

            if (!method.IsExtensionMethod || !IsFluentUpdate(method))
            {
                return;
            }

            Location location = GetInvocationLocation(syntax.Expression);

            context.ReportDiagnostic(Diagnostic.Create(IgnoredReturnValueRule, location, method.Name));
        }

        private static Location GetInvocationLocation(ExpressionSyntax expression)
        {
            switch (expression)
            {
                case MemberAccessExpressionSyntax member:
                    return member.Name.Identifier.GetLocation();
                case MemberBindingExpressionSyntax binding:
                    return binding.Name.Identifier.GetLocation();
                case SimpleNameSyntax name:
                    return name.Identifier.GetLocation();
                default:
                    return expression.GetLocation();
            }
        }

        private static LocalizableResourceString GetResourceString(string name)
        {
            return new LocalizableResourceString(name, ResourceManager, typeof(IgnoredReturnValueAnalyzer_Resources));
        }

        private static bool IsFluentUpdate(IMethodSymbol method)
        {
            // Each project has its own internal marker, including libraries referenced by the current compilation.
            INamedTypeSymbol marker = method.ContainingAssembly.GetTypeByMetadataName(MarkerName);

            return marker != null && method
                .GetAttributes()
                .Any(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, marker));
        }
    }
}