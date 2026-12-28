namespace Fluentify.Semantics;

using System.Collections.Immutable;
using Fluentify.Model;
using Fluentify.Syntax;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using static Fluentify.Semantics.ShortcutResolver_Resources;

/// <summary>
/// Resolves shortcuts for one subject while its property and attribute symbols are available.
/// </summary>
internal sealed class ShortcutResolver(
    INamedTypeSymbol subject,
    Compilation compilation,
    Action<Diagnostic>? reportDiagnostic,
    CancellationToken cancellationToken)
{
    private static readonly DiagnosticDescriptor _invalid = CreateRule("FLTFY18", nameof(InvalidTitle), nameof(InvalidMessage));
    private static readonly DiagnosticDescriptor _conflict = CreateRule("FLTFY19", nameof(ConflictTitle), nameof(ConflictMessage));
    private readonly HashSet<string> _names = new(StringComparer.Ordinal);

    internal void Reserve(string name)
    {
        _ = _names.Add(name);
    }

    internal IReadOnlyList<(string Name, string Expression, bool IsNamedValue)> Resolve(IPropertySymbol property, Pattern? pattern)
    {
        List<(string, string, bool)>? shortcuts = default;

        foreach ((INamedTypeSymbol owner, AttributeData attribute) in GetAttributes(property))
        {
            if (attribute.AttributeClass?.ToDisplayString() != "Fluentify.ShortcutAttribute")
            {
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            string? name = GetShortcutName(attribute);

            if (name is null)
            {
                Report(attribute, _invalid, property.Name, InvalidName);

                continue;
            }

            if (ResolveShortcut(owner, attribute, property, pattern, name) is { } shortcut)
            {
                shortcuts ??= [];
                shortcuts.Add(shortcut);
            }
        }

        return shortcuts ?? [];
    }

    private static DiagnosticDescriptor CreateRule(string id, string title, string message)
    {
        return new DiagnosticDescriptor(
            id,
            new LocalizableResourceString(title, ResourceManager, typeof(ShortcutResolver_Resources)),
            new LocalizableResourceString(message, ResourceManager, typeof(ShortcutResolver_Resources)),
            "Usage",
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            helpLinkUri: $"https://github.com/MooVC/Fluentify/blob/master/docs/rules/{id}.md");
    }

    // A compiled attribute contains only the folded string. The generated method preserves whether it named a member.
    private static IMethodSymbol? FindExportedShortcut(INamedTypeSymbol owner, string shortcut)
    {
        return owner.ContainingNamespace
            .GetTypeMembers(GetExtensionClassName(owner))
            .SelectMany(type => type.GetMembers(shortcut))
            .OfType<IMethodSymbol>()
            .FirstOrDefault(method => method.IsExtensionMethod && method.Parameters.Length == 1
                && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type.OriginalDefinition, owner.OriginalDefinition)
                && method
                    .GetAttributes()
                    .Any(attribute => attribute.AttributeClass?.ToDisplayString() == "Fluentify.Internal.FluentUpdateAttribute"));
    }

    private static string GetExtensionClassName(INamedTypeSymbol subject)
    {
        var names = new Stack<string>();

        for (INamedTypeSymbol? type = subject; type is not null; type = type.ContainingType)
        {
            names.Push(type.Name);
        }

        return string.Concat(names) + "Extensions";
    }

    private static ISymbol? GetReferencedMember(INameOfOperation operation, ITypeSymbol declaringType)
    {
        if (operation.Argument is not IMemberReferenceOperation reference)
        {
            return default;
        }

        bool declaredOnPropertyType = SymbolEqualityComparer.Default.Equals(declaringType, reference.Member.ContainingType);

        return declaredOnPropertyType ? reference.Member : default;
    }

    private static string? GetShortcutName(AttributeData attribute)
    {
        ImmutableArray<TypedConstant> arguments = attribute.ConstructorArguments;

        if (arguments.IsEmpty || arguments[0].Value is not string name)
        {
            return default;
        }

        bool isValidName = SyntaxFacts.IsValidIdentifier(name)
            && DescriptorAttributeGenerator.Pattern.IsMatch(name);

        return isValidName ? name : default;
    }

    private static bool IsNamedStaticMember(ISymbol member)
    {
        return member.IsStatic && member.CanBeReferencedByName;
    }

    private bool CanAssignConstant(ExpressionSyntax? syntax, ITypeSymbol source, ITypeSymbol destination)
    {
        // Some conversions depend on the constant's value, for example assigning 1 to a byte.
        return compilation.ClassifyConversion(source, destination).IsImplicit
            || (syntax is not null && compilation
                .GetSemanticModel(syntax.SyntaxTree)
                .ClassifyConversion(syntax, destination)
                .IsImplicit);
    }

    private bool Conflicts(string name)
    {
        if (name == "With" && !subject.IsRecord)
        {
            return true;
        }

        if (HasTypeParameter(name))
        {
            return true;
        }

        for (INamedTypeSymbol? type = subject; type is not null; type = type.BaseType)
        {
            bool hasCallableMember = type
                .GetMembers(name)
                .Any(IsCallableWithoutArguments);

            if (hasCallableMember)
            {
                return true;
            }
        }

        return name == GetExtensionClassName(subject);
    }

    private string FormatMemberExpression(INamedTypeSymbol type, string name, ITypeSymbol source, ITypeSymbol destination)
    {
        string identifier = SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : $"@{name}";

        bool nullableSource = source is { IsReferenceType: true, NullableAnnotation: NullableAnnotation.Annotated }
            && destination.IsReferenceType && destination.NullableAnnotation != NullableAnnotation.Annotated
            && compilation is CSharpCompilation { LanguageVersion: >= LanguageVersion.CSharp8 };

        string suffix = nullableSource ? "!" : string.Empty;

        return $"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{identifier}{suffix}";
    }

    private IEnumerable<(INamedTypeSymbol Owner, AttributeData Attribute)> GetAttributes(IPropertySymbol property)
    {
        foreach (AttributeData attribute in property.GetAttributes())
        {
            yield return (property.ContainingType, attribute);
        }

        for (INamedTypeSymbol? type = subject; type is { IsRecord: true }; type = type.BaseType)
        {
            IEnumerable<AttributeData> attributes = type.InstanceConstructors
                .SelectMany(constructor => constructor.Parameters)
                .Where(parameter => MatchesProperty(parameter, property))
                .SelectMany(parameter => parameter.GetAttributes());

            foreach (AttributeData attribute in attributes)
            {
                yield return (type, attribute);
            }

            if (SymbolEqualityComparer.Default.Equals(type, property.ContainingType))
            {
                yield break;
            }
        }
    }

    private string? GetConstantExpression(ExpressionSyntax? syntax, ITypeSymbol source, object value, ITypeSymbol destination)
    {
        if (!CanAssignConstant(syntax, source, destination) || ConstantExpression.Format(value) is not string literal)
        {
            return default;
        }

        return $"({source.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})({literal})";
    }

    private string? GetExpression(AttributeData attribute, ITypeSymbol destination, IMethodSymbol? exported, out bool isNamedValue)
    {
        isNamedValue = exported
            ?.GetAttributes()
            .Any(marker => marker.AttributeClass?.ToDisplayString() == "Fluentify.Internal.NamedValueAttribute") == true;
        ImmutableArray<TypedConstant> arguments = attribute.ConstructorArguments;

        if (arguments.Length == 3 && arguments[1].Value is INamedTypeSymbol type && arguments[2].Value is string name)
        {
            ISymbol? member = type
                .GetMembers(name)
                .FirstOrDefault(IsNamedStaticMember);

            return GetMemberExpression(member, destination);
        }

        if (arguments.Length != 2)
        {
            return default;
        }

        TypedConstant argument = arguments[1];
        bool isConstant = argument.Kind is TypedConstantKind.Primitive or TypedConstantKind.Enum;

        if (!isConstant || argument.Type is not { } source || argument.Value is not { } value)
        {
            return default;
        }

        if (!compilation.IsSymbolAccessibleWithin(source, compilation.Assembly))
        {
            return default;
        }

        return GetValueExpression(GetValueSyntax(attribute), source, value, destination, ref isNamedValue);
    }

    private string? GetMemberExpression(ISymbol? member, ITypeSymbol destination)
    {
        if (member?.ContainingType is not { } type)
        {
            return default;
        }

        bool canReference = IsNamedStaticMember(member)
            && !type.IsUnboundGenericType
            && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly);

        if (!canReference)
        {
            return default;
        }

        ITypeSymbol? source = GetMemberType(member);

        if (source is null || !compilation.ClassifyConversion(source, destination).IsImplicit)
        {
            return default;
        }

        return FormatMemberExpression(type, member.Name, source, destination);
    }

    private ITypeSymbol? GetMemberType(ISymbol member)
    {
        return member switch
        {
            IFieldSymbol field when compilation.IsSymbolAccessibleWithin(field, compilation.Assembly) => field.Type,
            IPropertySymbol { GetMethod: { IsAbstract: false, IsVirtual: false } getter } property when compilation.IsSymbolAccessibleWithin(getter, compilation.Assembly) => property.Type,
            _ => default,
        };
    }

    private INameOfOperation? GetNameOfOperation(ExpressionSyntax? syntax)
    {
        if (syntax is not InvocationExpressionSyntax)
        {
            return default;
        }

        return compilation
            .GetSemanticModel(syntax.SyntaxTree)
            .GetOperation(syntax, cancellationToken) as INameOfOperation;
    }

    private string? GetValueExpression(
        ExpressionSyntax? syntax,
        ITypeSymbol source,
        object value,
        ITypeSymbol destination,
        ref bool isNamedValue)
    {
        if (value is string memberName)
        {
            ITypeSymbol declaringType = destination is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
                ? nullable.TypeArguments[0]
                : destination;

            if (isNamedValue)
            {
                ISymbol? member = declaringType
                    .GetMembers(memberName)
                    .FirstOrDefault();

                return GetMemberExpression(member, destination);
            }

            INameOfOperation? operation = GetNameOfOperation(syntax);

            if (operation is not null)
            {
                isNamedValue = true;

                return GetMemberExpression(GetReferencedMember(operation, declaringType), destination);
            }
        }

        return GetConstantExpression(syntax, source, value, destination);
    }

    private ExpressionSyntax? GetValueSyntax(AttributeData attribute)
    {
        SyntaxReference? reference = attribute.ApplicationSyntaxReference;
        if (reference is null)
        {
            return default;
        }

        bool hasSource = compilation.ContainsSyntaxTree(reference.SyntaxTree);

        if (!hasSource)
        {
            return default;
        }

        var syntax = reference.GetSyntax(cancellationToken) as AttributeSyntax;

        if (syntax?.ArgumentList?.Arguments is not { Count: 2 } arguments)
        {
            return default;
        }

        ExpressionSyntax value = arguments[0].NameColon?.Name.Identifier.ValueText == "value"
            ? arguments[0].Expression
            : arguments[1].Expression;

        while (value is ParenthesizedExpressionSyntax parenthesized)
        {
            value = parenthesized.Expression;
        }

        return value;
    }

    private bool HasTypeParameter(string name)
    {
        for (INamedTypeSymbol? type = subject; type is not null; type = type.ContainingType)
        {
            if (type.TypeParameters.Any(parameter => parameter.Name == name))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsCallableWithoutArguments(ISymbol member)
    {
        IMethodSymbol? method = member switch
        {
            IMethodSymbol candidate => candidate,
            IFieldSymbol { Type: INamedTypeSymbol field } => field.DelegateInvokeMethod,
            IPropertySymbol { Type: INamedTypeSymbol property } => property.DelegateInvokeMethod,
            _ => default,
        };

        return !member.IsStatic && method is { Arity: 0 }
            && method.Parameters.All(parameter => parameter.IsOptional || parameter.IsParams)
            && compilation.IsSymbolAccessibleWithin(member, compilation.Assembly);
    }

    private bool MatchesProperty(IParameterSymbol parameter, IPropertySymbol property)
    {
        bool matchesProperty = parameter.Name == property.Name
            && !parameter.GetAttributes().IsEmpty
            && SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type);

        if (!matchesProperty)
        {
            return false;
        }

        return parameter.DeclaringSyntaxReferences.IsEmpty || parameter.DeclaringSyntaxReferences.Any(reference =>
            reference.GetSyntax(cancellationToken) is ParameterSyntax { Parent.Parent: RecordDeclarationSyntax });
    }

    private void Report(AttributeData attribute, DiagnosticDescriptor rule, params object[] arguments)
    {
        SyntaxReference? reference = attribute.ApplicationSyntaxReference;

        Location? location = reference is not null && compilation.ContainsSyntaxTree(reference.SyntaxTree)
            ? reference
                .GetSyntax(cancellationToken)
                .GetLocation()
            : subject.Locations.FirstOrDefault();

        reportDiagnostic?.Invoke(Diagnostic.Create(rule, location, arguments));
    }

    private (string Name, string Expression, bool IsNamedValue)? ResolveShortcut(
        INamedTypeSymbol owner,
        AttributeData attribute,
        IPropertySymbol property,
        Pattern? pattern,
        string name)
    {
        IMethodSymbol? exported = default;

        if (!SymbolEqualityComparer.Default.Equals(owner.ContainingAssembly, compilation.Assembly))
        {
            // A library may also have attributes on secondary constructors that never generated a shortcut.
            exported = FindExportedShortcut(owner, name);

            if (exported is null)
            {
                return default;
            }
        }

        if (pattern != Pattern.Scalar)
        {
            Report(attribute, _invalid, property.Name, ScalarRequired);

            return default;
        }

        string? expression = GetExpression(attribute, property.Type, exported, out bool isNamedValue);

        if (expression is null)
        {
            Report(attribute, _invalid, property.Name, string.Format(InvalidValue, property.Type.ToDisplayString()));

            return default;
        }

        if (Conflicts(name) || !_names.Add(name))
        {
            Report(attribute, _conflict, name, subject.Name);

            return default;
        }

        return (name, expression, isNamedValue);
    }
}