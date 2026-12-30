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

            // Roslyn also represents expression bodies that return void as implicit expression statements.
            context.RegisterOperationAction(AnalyzeExpressionStatement, OperationKind.ExpressionStatement);
        }

        private static void AnalyzeExpressionStatement(OperationAnalysisContext context)
        {
            var statement = (IExpressionStatementOperation)context.Operation;
            IInvocationOperation invocation = GetIgnoredInvocation(statement);

            if (!(invocation?.Syntax is InvocationExpressionSyntax syntax))
            {
                return;
            }

            IMethodSymbol method = invocation.TargetMethod.ReducedFrom ?? invocation.TargetMethod;

            if (!method.IsExtensionMethod || !HasFluentUpdateMarker(method))
            {
                return;
            }

            Location location = GetMethodNameLocation(syntax.Expression);

            context.ReportDiagnostic(Diagnostic.Create(IgnoredReturnValueRule, location, method.Name));
        }

        private static IInvocationOperation GetIgnoredInvocation(IExpressionStatementOperation statement)
        {
            IOperation expression = statement.Operation;

            while (expression is IConditionalAccessOperation access)
            {
                expression = access.WhenNotNull;
            }

            return expression as IInvocationOperation;
        }

        private static Location GetMethodNameLocation(ExpressionSyntax expression)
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

        private static bool HasFluentUpdateMarker(IMethodSymbol method)
        {
            INamedTypeSymbol declaringAssemblyMarker = method.ContainingAssembly.GetTypeByMetadataName(MarkerName);

            return declaringAssemblyMarker != default && method
                .GetAttributes()
                .Any(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, declaringAssemblyMarker));
        }
    }
}