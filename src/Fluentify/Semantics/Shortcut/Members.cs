namespace Fluentify.Semantics.Shortcut
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using static Fluentify.Semantics.Shortcut.Members_Resources;

    /// <summary>
    /// Tracks the generated signatures and available configuration targets for one subject.
    /// </summary>
    internal sealed class Members
    {
        private const string ConflictId = "FLTFY19";

        private readonly HashSet<string> _builderCalls = new HashSet<string>(StringComparer.Ordinal);
        private readonly Compilation _compilation;
        private readonly Dictionary<string, IPropertySymbol> _configurationTargets = new Dictionary<string, IPropertySymbol>(StringComparer.Ordinal);
        private readonly Overloads _overloads;
        private readonly HashSet<string> _parameterlessCalls = new HashSet<string>(StringComparer.Ordinal);
        private readonly INamedTypeSymbol _subject;

        internal Members(INamedTypeSymbol subject, Compilation compilation, CancellationToken cancellationToken)
        {
            _compilation = compilation;
            _overloads = new Overloads(compilation, cancellationToken);
            _subject = subject;
        }

        internal static DiagnosticDescriptor ConflictRule { get; } = new DiagnosticDescriptor(
            ConflictId,
            new LocalizableResourceString(nameof(ConflictTitle), ResourceManager, typeof(Members_Resources)),
            new LocalizableResourceString(nameof(ConflictMessage), ResourceManager, typeof(Members_Resources)),
            "Usage",
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            helpLinkUri: $"https://github.com/MooVC/Fluentify/blob/master/docs/rules/{ConflictId}.md");

        internal static bool AcceptsOneArgument(IMethodSymbol method)
        {
            if (method.Parameters.IsEmpty)
            {
                return false;
            }

            RefKind kind = method.Parameters[0].RefKind;

            return (kind == RefKind.None || kind == RefKind.In)
                && method.Parameters
                    .Skip(1)
                    .All(parameter => parameter.IsOptional || parameter.IsParams);
        }

        internal static IMethodSymbol FindExportedShortcut(INamedTypeSymbol owner, Declaration declaration)
        {
            return FindExportedUpdates(owner, declaration.Name)
                .FirstOrDefault(method => IsExportedShortcut(method, declaration));
        }

        internal static IEnumerable<IMethodSymbol> FindExportedUpdates(INamedTypeSymbol owner, string name = default)
        {
            return owner.ContainingNamespace
                .GetTypeMembers(GetExtensionClassName(owner))
                .SelectMany(type => name == default ? type.GetMembers() : type.GetMembers(name))
                .OfType<IMethodSymbol>()
                .Where(method => method.IsExtensionMethod && !method.Parameters.IsEmpty)
                .Where(method => SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type.OriginalDefinition, owner.OriginalDefinition))
                .Where(method => method
                    .GetAttributes()
                    .Any(attribute => attribute.AttributeClass?.ToDisplayString() == "Fluentify.Internal.FluentUpdateAttribute"));
        }

        internal static string GetExtensionClassName(INamedTypeSymbol subject)
        {
            var names = new Stack<string>();

            for (INamedTypeSymbol type = subject; type != default; type = type.ContainingType)
            {
                names.Push(type.Name);
            }

            return string.Concat(names) + "Extensions";
        }

        internal bool ConflictsWithCollectionUpdate(string name, bool parameterless)
        {
            if (IsReservedName(name) || _overloads.HasUpdate(name))
            {
                return true;
            }

            IEnumerable<IMethodSymbol> methods = GetCallableMethods(name);

            return parameterless ? methods.Any(AcceptsNoArguments) : methods.Any();
        }

        internal void RegisterProperty(IPropertySymbol symbol, Property property)
        {
            _overloads.Register(symbol, property);

            if (property.Kind.Pattern != Pattern.Scalar)
            {
                _ = _parameterlessCalls.Add(property.Descriptor);
                bool supportsElementBuilder = property.Kind.Member.IsBuildable && !property.Kind.Member.IsFrameworkType;

                if (supportsElementBuilder)
                {
                    _ = _builderCalls.Add(property.Descriptor);
                }

                return;
            }

            if (!property.Kind.Type.IsFrameworkType)
            {
                _ = _builderCalls.Add(property.Descriptor);

                if (!property.SkipsAutoInitialization)
                {
                    _configurationTargets[property.Name] = symbol;
                }
            }
        }

        internal bool TryGetConfigurationTargetType(
            IPropertySymbol property,
            Declaration declaration,
            out ITypeSymbol target,
            out string error)
        {
            target = default;
            error = default;

            if (!declaration.SpecifiesConfigure)
            {
                return true;
            }

            string targetName = declaration.Configure;
            IPropertySymbol candidate = default;
            bool canConfigure = targetName != default
                && targetName != property.Name
                && _configurationTargets.TryGetValue(targetName, out candidate)
                && CanConfigure(candidate);

            if (!canConfigure)
            {
                error = string.Format(InvalidConfiguration, targetName);

                return false;
            }

            target = candidate.Type;

            return true;
        }

        internal bool TryReserve(string name, ITypeSymbol target)
        {
            HashSet<string> reservedCalls = target == default ? _parameterlessCalls : _builderCalls;

            if (reservedCalls.Contains(name) || IsReservedName(name) || ConflictsWithInstanceMember(name, target))
            {
                return false;
            }

            return _overloads.TryReserveBuilder(name, target) && reservedCalls.Add(name);
        }

        internal bool TryReserveParameters(string name, ITypeSymbol[] types)
        {
            if (IsReservedName(name) || ConflictsWithInstanceMember(name, types))
            {
                return false;
            }

            return _overloads.TryReserve(name, types);
        }

        private static bool AcceptsNoArguments(IMethodSymbol method)
        {
            return method.Arity == 0 && method.Parameters.All(parameter => parameter.IsOptional || parameter.IsParams);
        }

        private static ITypeSymbol GetSingleArgumentType(IMethodSymbol method)
        {
            IParameterSymbol first = method.Parameters[0];

            return first.IsParams && first.Type is IArrayTypeSymbol array
                ? array.ElementType
                : first.Type;
        }

        private static bool IsExportedShortcut(IMethodSymbol method, Declaration declaration)
        {
            bool hasBuilder = declaration.SpecifiesConfigure;
            int parameterCount = hasBuilder ? 2 : 1;

            if (!declaration.Parameters.IsDefaultOrEmpty)
            {
                parameterCount = declaration.Parameters.Length + 1;
            }

            return method.Parameters.Length == parameterCount
                && (!hasBuilder || method.Parameters[1].Name == "builder");
        }

        private bool AcceptsBuilderLambda(ITypeSymbol target, ITypeSymbol parameter)
        {
            IMethodSymbol invoke = (parameter as INamedTypeSymbol)?.DelegateInvokeMethod;

            return invoke != default
                && invoke.RefKind == RefKind.None
                && invoke.Parameters.Length == 1
                && invoke.Parameters[0].RefKind == RefKind.None
                && SymbolEqualityComparer.Default.Equals(invoke.Parameters[0].Type, target)
                && _compilation.ClassifyConversion(target, invoke.ReturnType).IsImplicit;
        }

        private bool BindsBuilderCall(string name, ITypeSymbol target, IMethodSymbol[] candidates)
        {
            string type = target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string builderLambda = $"({type} item) => item";
            string builderValue = $"default(global::System.Func<{type}, {type}>)";

            return BindsToInstanceMember(name, builderLambda, candidates)
                || BindsToInstanceMember(name, builderValue, candidates);
        }

        private bool BindsToInstanceMember(string name, string arguments, IMethodSymbol[] candidates)
        {
            SyntaxReference declaration = _subject.DeclaringSyntaxReferences.FirstOrDefault();

            if (declaration == default)
            {
                return false;
            }

            // Roslyn needs the subject's type parameters in scope to infer generic arguments and check constraints.
            int positionInsideSubject = declaration.Span.End - 1;
            SemanticModel model = _compilation.GetSemanticModel(declaration.SyntaxTree);
            string receiver = _subject.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            ExpressionSyntax call = SyntaxFactory.ParseExpression($"default({receiver}).{name}({arguments})");
            SymbolInfo binding = model.GetSpeculativeSymbolInfo(positionInsideSubject, call, SpeculativeBindingOption.BindAsExpression);

            if (binding.Symbol is IMethodSymbol selected)
            {
                return IsCandidate(selected);
            }

            bool unresolvedOverloads = binding.CandidateSymbols
                .OfType<IMethodSymbol>()
                .Count(IsCandidate) > 1;

            return unresolvedOverloads && IsAmbiguousCall(declaration, call);

            bool IsCandidate(IMethodSymbol method)
            {
                return candidates.Any(candidate => SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, method.OriginalDefinition));
            }
        }

        private bool CanConfigure(IPropertySymbol target)
        {
            return !target.Type.IsValueType
                && target.GetMethod is IMethodSymbol getter
                && _compilation.IsSymbolAccessibleWithin(getter, _compilation.Assembly);
        }

        private bool CanPassBuilder(ITypeSymbol target, INamedTypeSymbol builderType, ITypeSymbol parameter)
        {
            bool acceptsBuilderValue = builderType != default && _compilation.ClassifyConversion(builderType, parameter).IsImplicit;

            return acceptsBuilderValue || AcceptsBuilderLambda(target, parameter);
        }

        private bool ConflictsWithInstanceMember(string name, ITypeSymbol[] types)
        {
            IMethodSymbol[] candidates = GetCallableMethods(name)
                .ToArray();

            if (candidates.Length == 0)
            {
                return false;
            }

            IEnumerable<string> arguments = types.Select(type => $"default({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})");

            return BindsToInstanceMember(name, string.Join(", ", arguments), candidates);
        }

        private bool ConflictsWithInstanceMember(string name, ITypeSymbol target)
        {
            IEnumerable<IMethodSymbol> methods = GetCallableMethods(name);

            if (target == default)
            {
                return methods.Any(AcceptsNoArguments);
            }

            IMethodSymbol[] candidates = methods
                .Where(AcceptsOneArgument)
                .ToArray();

            return HasBuilderConflict(name, target, candidates);
        }

        private IMethodSymbol GetCallableMethod(ISymbol member)
        {
            if (member.IsStatic || !_compilation.IsSymbolAccessibleWithin(member, _compilation.Assembly))
            {
                return default;
            }

            if (member is IMethodSymbol method)
            {
                return method;
            }

            ITypeSymbol type = (member as IFieldSymbol)?.Type ?? (member as IPropertySymbol)?.Type;

            return (type as INamedTypeSymbol)?.DelegateInvokeMethod;
        }

        private IEnumerable<IMethodSymbol> GetCallableMethods(string name)
        {
            for (INamedTypeSymbol type = _subject; type != default; type = type.BaseType)
            {
                foreach (ISymbol member in type.GetMembers(name))
                {
                    if (GetCallableMethod(member) is IMethodSymbol method)
                    {
                        yield return method;
                    }
                }
            }
        }

        private bool HasBuilderConflict(string name, ITypeSymbol target, IMethodSymbol[] candidates)
        {
            if (candidates.Length == 0)
            {
                return false;
            }

            INamedTypeSymbol builderType = _compilation
                .GetTypeByMetadataName("System.Func`2")
                ?.Construct(target, target);

            // Ambiguous instance calls also hide extensions, even though Roslyn selects no single method.
            bool hasNonGenericMatch = candidates
                .Where(method => !method.IsGenericMethod)
                .Select(GetSingleArgumentType)
                .Any(parameter => CanPassBuilder(target, builderType, parameter));
            bool hasGenericOverloads = candidates.Any(method => method.IsGenericMethod);

            return hasNonGenericMatch || (hasGenericOverloads && BindsBuilderCall(name, target, candidates));
        }

        private bool HasTypeParameter(string name)
        {
            for (INamedTypeSymbol type = _subject; type != default; type = type.ContainingType)
            {
                if (type.TypeParameters.Any(parameter => parameter.Name == name))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsAmbiguousCall(SyntaxReference declaration, ExpressionSyntax call)
        {
            var subject = (TypeDeclarationSyntax)declaration.GetSyntax();
            var marker = new SyntaxAnnotation();
            MethodDeclarationSyntax probe = SyntaxFactory
                .MethodDeclaration(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.VoidKeyword)), "__FluentifyProbe")
                .WithExpressionBody(SyntaxFactory.ArrowExpressionClause(call))
                .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken))
                .WithAdditionalAnnotations(marker);
            SyntaxTree original = declaration.SyntaxTree;
            SyntaxNode root = original
                .GetRoot()
                .ReplaceNode(subject, subject.AddMembers(probe));
            SyntaxTree updated = original.WithRootAndOptions(root, original.Options);
            SyntaxNode method = updated
                .GetRoot()
                .GetAnnotatedNodes(marker)
                .Single();

            return _compilation
                .ReplaceSyntaxTree(original, updated)
                .GetSemanticModel(updated)
                .GetDiagnostics(method.Span)
                .Any(diagnostic => diagnostic.Id == "CS0121");
        }

        private bool IsReservedName(string name)
        {
            return (name == "With" && !_subject.IsRecord)
                || name == GetExtensionClassName(_subject)
                || HasTypeParameter(name);
        }
    }
}