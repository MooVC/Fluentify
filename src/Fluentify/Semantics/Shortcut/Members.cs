namespace Fluentify.Semantics.Shortcut
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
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

        private readonly Compilation _compilation;
        private readonly Overloads _overloads;
        private readonly HashSet<(string Name, bool HasBuilder)> _signatures = new HashSet<(string Name, bool HasBuilder)>();
        private readonly INamedTypeSymbol _subject;
        private readonly Dictionary<string, IPropertySymbol> _targets = new Dictionary<string, IPropertySymbol>(StringComparer.Ordinal);

        internal Members(INamedTypeSymbol subject, Compilation compilation)
        {
            _compilation = compilation;
            _overloads = new Overloads(compilation);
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

        internal static IMethodSymbol FindExportedShortcut(INamedTypeSymbol owner, Declaration declaration)
        {
            return owner.ContainingNamespace
                .GetTypeMembers(GetExtensionClassName(owner))
                .SelectMany(type => type.GetMembers(declaration.Name))
                .OfType<IMethodSymbol>()
                .FirstOrDefault(method => IsExportedShortcut(method, owner, declaration));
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

        internal bool ConflictsWithCollectionUpdate(string name, bool replace)
        {
            return IsReserved(name)
                || _overloads.HasUpdate(name)
                || GetCallableMethods(name).Any(method => replace || AcceptsNoArguments(method));
        }

        internal void Register(IPropertySymbol symbol, Property property)
        {
            _overloads.Register(symbol, property);

            if (property.Kind.Pattern != Pattern.Scalar)
            {
                // A params collection update can be called without arguments.
                _ = _signatures.Add((property.Descriptor, false));

                if (property.Kind.Member.IsBuildable && !property.Kind.Member.IsFrameworkType)
                {
                    _ = _signatures.Add((property.Descriptor, true));
                }

                return;
            }

            if (!property.Kind.Type.IsFrameworkType)
            {
                _ = _signatures.Add((property.Descriptor, true));
                _targets[property.Name] = symbol;
            }
        }

        internal bool TryGetTargetType(IPropertySymbol property, string configure, out ITypeSymbol target, out string error)
        {
            target = default;
            error = default;

            if (configure is null)
            {
                return true;
            }

            bool canConfigure = _targets.TryGetValue(configure, out IPropertySymbol candidate)
                && configure != property.Name
                && CanConfigure(candidate);

            if (!canConfigure)
            {
                error = string.Format(InvalidConfiguration, configure);

                return false;
            }

            target = candidate.Type;

            return true;
        }

        internal bool TryReserve(string name, ITypeSymbol target)
        {
            (string Name, bool HasBuilder) signature = (name, target != default);

            if (_signatures.Contains(signature) || Conflicts(name, target))
            {
                return false;
            }

            return _overloads.TryReserveBuilder(name, target) && _signatures.Add(signature);
        }

        internal bool TryReserveParameters(string name, ITypeSymbol[] types)
        {
            if (IsReserved(name))
            {
                return false;
            }

            IMethodSymbol[] candidates = GetCallableMethods(name).ToArray();

            if (candidates.Length != 0)
            {
                IEnumerable<string> arguments = types.Select(type => $"default({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})");

                if (BindsInvocation(name, string.Join(", ", arguments), candidates))
                {
                    return false;
                }
            }

            return _overloads.TryReserve(name, types);
        }

        private static bool AcceptsNoArguments(IMethodSymbol method)
        {
            return method.Arity == 0 && method.Parameters.All(parameter => parameter.IsOptional || parameter.IsParams);
        }

        private static bool AcceptsOneArgument(IMethodSymbol method)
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

        private static ITypeSymbol GetArgumentType(IMethodSymbol method)
        {
            IParameterSymbol first = method.Parameters[0];

            return first.IsParams && first.Type is IArrayTypeSymbol array
                ? array.ElementType
                : first.Type;
        }

        private static bool IsExportedShortcut(IMethodSymbol method, INamedTypeSymbol owner, Declaration declaration)
        {
            bool hasBuilder = declaration.Configure != default;
            int parameterCount = hasBuilder ? 2 : 1;

            if (!declaration.Parameters.IsDefaultOrEmpty)
            {
                parameterCount = declaration.Parameters.Length + 1;
            }

            return method.IsExtensionMethod
                && method.Parameters.Length == parameterCount
                && (!hasBuilder || method.Parameters[1].Name == "builder")
                && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type.OriginalDefinition, owner.OriginalDefinition)
                && method
                    .GetAttributes()
                    .Any(attribute => attribute.AttributeClass?.ToDisplayString() == "Fluentify.Internal.FluentUpdateAttribute");
        }

        private bool AcceptsBuilder(string name, ITypeSymbol target, IMethodSymbol[] candidates)
        {
            if (candidates.Length == 0)
            {
                return false;
            }

            // Check each concrete overload because an ambiguous call also hides the shortcut.
            INamedTypeSymbol builder = _compilation
                .GetTypeByMetadataName("System.Func`2")
                ?.Construct(target, target);
            bool hasConcreteMatch = candidates
                .Where(method => !method.IsGenericMethod)
                .Select(GetArgumentType)
                .Any(parameter => CanPassBuilder(target, builder, parameter));
            bool hasGenericOverloads = candidates.Any(method => method.IsGenericMethod);

            return hasConcreteMatch || (hasGenericOverloads && BindsGenericOverload(name, target, candidates));
        }

        private bool BindsGenericOverload(string name, ITypeSymbol target, IMethodSymbol[] candidates)
        {
            string type = target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            return BindsInvocation(name, $"({type} item) => item", candidates)
                || BindsInvocation(name, $"default(global::System.Func<{type}, {type}>)", candidates);
        }

        private bool BindsInvocation(string name, string arguments, IMethodSymbol[] candidates)
        {
            SyntaxReference declaration = _subject.DeclaringSyntaxReferences.FirstOrDefault();

            if (declaration is null)
            {
                return false;
            }

            // Bind inside the subject so Roslyn can infer generic arguments and check constraints in scope.
            int position = declaration.Span.End - 1;
            SemanticModel model = _compilation.GetSemanticModel(declaration.SyntaxTree);
            string receiver = _subject.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            ExpressionSyntax call = SyntaxFactory.ParseExpression($"default({receiver}).{name}({arguments})");
            SymbolInfo binding = model.GetSpeculativeSymbolInfo(position, call, SpeculativeBindingOption.BindAsExpression);

            return binding.Symbol is IMethodSymbol selected
                && candidates.Any(candidate => SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, selected.OriginalDefinition));
        }

        private bool CanConfigure(IPropertySymbol target)
        {
            return !target.Type.IsValueType
                && !target.HasSkipAutoInitialization()
                && target.GetMethod is IMethodSymbol getter
                && _compilation.IsSymbolAccessibleWithin(getter, _compilation.Assembly);
        }

        private bool CanPassBuilder(ITypeSymbol target, INamedTypeSymbol builder, ITypeSymbol parameter)
        {
            if (builder != default && _compilation.ClassifyConversion(builder, parameter).IsImplicit)
            {
                return true;
            }

            // A lambda can bind to a custom delegate even when a Func variable cannot.
            IMethodSymbol invoke = (parameter as INamedTypeSymbol)?.DelegateInvokeMethod;

            return invoke != default
                && invoke.RefKind == RefKind.None
                && invoke.Parameters.Length == 1
                && invoke.Parameters[0].RefKind == RefKind.None
                && SymbolEqualityComparer.Default.Equals(invoke.Parameters[0].Type, target)
                && _compilation.ClassifyConversion(target, invoke.ReturnType).IsImplicit;
        }

        private bool Conflicts(string name, ITypeSymbol target)
        {
            if (IsReserved(name))
            {
                return true;
            }

            IEnumerable<IMethodSymbol> methods = GetCallableMethods(name);

            if (target is null)
            {
                return methods.Any(AcceptsNoArguments);
            }

            IMethodSymbol[] candidates = methods
                .Where(AcceptsOneArgument)
                .ToArray();

            return AcceptsBuilder(name, target, candidates);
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

        private bool IsReserved(string name)
        {
            return (name == "With" && !_subject.IsRecord)
                || name == GetExtensionClassName(_subject)
                || HasTypeParameter(name);
        }
    }
}