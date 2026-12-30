namespace Fluentify.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;
using static Fluentify.CodeFixes.AttributeFix_Resources;

internal static class AttributeFix
{
    internal static async Task RegisterAsync(CodeFixContext context, SyntaxNode root, Diagnostic diagnostic)
    {
        SyntaxNode node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

        AttributeSyntax? attribute = diagnostic.Id == "FLTFY06"
            ? await FindIgnoreAttributeAsync(context, node)
                .ConfigureAwait(false)
            : node.FirstAncestorOrSelf<AttributeSyntax>();

        if (attribute?.Parent is not AttributeListSyntax list)
        {
            return;
        }

        switch (diagnostic.Id)
        {
            case "FLTFY03":
            case "FLTFY05":
            case "FLTFY11":

                TypeDeclarationFix.RegisterFluentifyAttribute(context, root, diagnostic, attribute);
                break;

            case "FLTFY04":

                await RegisterCapitalizationAsync(context, root, diagnostic, node)
                    .ConfigureAwait(false);

                return;

            case "FLTFY10" when list.Parent is not TypeDeclarationSyntax:
                return;
        }

        RegisterRemoval(context, root, diagnostic, attribute, list);
    }

    private static async Task<AttributeSyntax?> FindIgnoreAttributeAsync(CodeFixContext context, SyntaxNode node)
    {
        PropertyDeclarationSyntax? property = node.FirstAncestorOrSelf<PropertyDeclarationSyntax>();

        if (property == default)
        {
            return default;
        }

        CancellationToken cancellationToken = context.CancellationToken;

        SemanticModel? model = await context.Document
            .GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(false);

        AttributeData? ignore = model
            ?.GetDeclaredSymbol(property, cancellationToken)
            ?.GetAttributes()
            .FirstOrDefault(candidate => candidate.AttributeClass?.ToDisplayString() == "Fluentify.IgnoreAttribute");

        if (ignore?.ApplicationSyntaxReference is not SyntaxReference reference)
        {
            return default;
        }

        return await reference
            .GetSyntaxAsync(cancellationToken)
            .ConfigureAwait(false) as AttributeSyntax;
    }

    private static string GetExtensionClassName(INamedTypeSymbol subject)
    {
        var names = new Stack<string>();

        for (INamedTypeSymbol? type = subject; type != default; type = type.ContainingType)
        {
            names.Push(type.Name);
        }

        return string.Concat(names) + "Extensions";
    }

    private static TextSpan GetRemovalSpan(AttributeListSyntax list, SourceText text)
    {
        TextLine firstLine = text.Lines.GetLineFromPosition(list.SpanStart);
        TextLine lastLine = text.Lines.GetLineFromPosition(list.Span.End);
        var before = TextSpan.FromBounds(firstLine.Start, list.SpanStart);
        var after = TextSpan.FromBounds(list.Span.End, lastLine.End);

        bool occupiesWholeLines = string.IsNullOrWhiteSpace(text.ToString(before))
            && string.IsNullOrWhiteSpace(text.ToString(after));

        if (occupiesWholeLines)
        {
            return TextSpan.FromBounds(firstLine.Start, lastLine.EndIncludingLineBreak);
        }

        int end = list.Span.End;

        while (end < lastLine.End && char.IsWhiteSpace(text[end]))
        {
            end++;
        }

        return TextSpan.FromBounds(list.SpanStart, end);
    }

    private static IEnumerable<ISymbol> GetDescriptorTargets(INamedTypeSymbol subject)
    {
        IEnumerable<ISymbol> properties = subject
            .GetMembers()
            .OfType<IPropertySymbol>();

        IEnumerable<IParameterSymbol> parameters = subject.InstanceConstructors
            .SelectMany(constructor => constructor.Parameters);

        return properties.Concat(parameters);
    }

    private static IEnumerable<IMethodSymbol> GetFallbackMethods(INamedTypeSymbol subject, string memberName)
    {
        IPropertySymbol? property = GetHierarchy(subject)
            .SelectMany(type => type.GetMembers(memberName))
            .OfType<IPropertySymbol>()
            .FirstOrDefault();

        if (property == default)
        {
            return [];
        }

        ITypeSymbol type = property.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : property.Type;
        string fallback = type.SpecialType == SpecialType.System_Boolean ? memberName : $"With{memberName}";

        return subject.ContainingNamespace
            .GetTypeMembers(GetExtensionClassName(subject))
            .SelectMany(extensions => extensions.GetMembers(fallback))
            .OfType<IMethodSymbol>()
            .Where(method => method.IsExtensionMethod && method
                .GetAttributes()
                .Any(attribute => attribute.AttributeClass?.ToDisplayString() == "Fluentify.Internal.FluentUpdateAttribute"));
    }

    private static IEnumerable<INamedTypeSymbol> GetHierarchy(INamedTypeSymbol subject)
    {
        for (INamedTypeSymbol? type = subject; type != default; type = type.BaseType)
        {
            yield return type;
        }
    }

    private static bool HasCompetingDescriptor(INamedTypeSymbol subject, string value)
    {
        return GetHierarchy(subject)
            .SelectMany(GetDescriptorTargets)
            .Where(member => member
                .GetAttributes()
                .Any(attribute => IsDescriptor(attribute, value)))
            .Select(member => member.Name)
            .Distinct()
            .Skip(1)
            .Any();
    }

    private static bool HasDerivedConflict(INamedTypeSymbol derived, string value, string name)
    {
        bool isFluent = derived
            .GetAttributes()
            .Any(attribute => attribute.AttributeClass?.ToDisplayString() == "Fluentify.FluentifyAttribute");

        if (!isFluent)
        {
            return false;
        }

        string extensions = GetExtensionClassName(derived);

        bool hasGeneratedMethod = derived.ContainingNamespace
            .GetTypeMembers(extensions)
            .Any(type => !type.GetMembers(name).IsEmpty);

        return hasGeneratedMethod || name == extensions || HasCompetingDescriptor(derived, value);
    }

    private static async Task<bool> HasFallbackReferencesAsync(
        CodeFixContext context,
        IEnumerable<INamedTypeSymbol> subjects,
        string memberName)
    {
        Solution solution = context.Document.Project.Solution;
        IEnumerable<IMethodSymbol> methods = subjects.SelectMany(type => GetFallbackMethods(type, memberName));

        foreach (IMethodSymbol method in methods)
        {
            IEnumerable<ReferencedSymbol> references = await SymbolFinder
                .FindReferencesAsync(method, solution, context.CancellationToken)
                .ConfigureAwait(false);
            bool used = references
                .SelectMany(reference => reference.Locations)
                .Any(location => location.Document is not SourceGeneratedDocument);

            if (used)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsDescriptor(AttributeData attribute, string value)
    {
        return attribute.AttributeClass?.ToDisplayString() == "Fluentify.DescriptorAttribute"
            && attribute.ConstructorArguments.Length == 1
            && attribute.ConstructorArguments[0].Value as string == value;
    }

    private static bool CanHideProperty(ISymbol member)
    {
        return member.CanBeReferencedByName && member is not INamedTypeSymbol { Arity: > 0 };
    }

    private static bool IsAccessibleFromExtensions(ISymbol member, IAssemblySymbol assembly)
    {
        if (member.DeclaredAccessibility == Accessibility.Public)
        {
            return true;
        }

        bool allowsInternalAccess = member.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedOrInternal;

        return allowsInternalAccess
            && (SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, assembly) || member.ContainingAssembly.GivesAccessTo(assembly));
    }

    private static bool IsPropertyHidden(INamedTypeSymbol derived, INamedTypeSymbol subject, string memberName)
    {
        bool hidden = false;

        foreach (INamedTypeSymbol type in GetHierarchy(derived))
        {
            if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, subject.OriginalDefinition))
            {
                return hidden;
            }

            hidden |= type
                .GetMembers(memberName)
                .Where(CanHideProperty)
                .Any(member => IsAccessibleFromExtensions(member, derived.ContainingAssembly));
        }

        return false;
    }

    private static bool IsLowercaseDescriptor(string value)
    {
        return value.Length > 0
            && value[0] is >= 'a' and <= 'z'
            && value.All(character => character is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9'));
    }

    private static async Task<bool> IsNameAvailableAsync(CodeFixContext context, SyntaxNode node, string value, string name)
    {
        TypeDeclarationSyntax? declaration = node.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        CancellationToken cancellationToken = context.CancellationToken;

        SemanticModel? model = await context.Document
            .GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(false);

        if (declaration == default || model?.GetDeclaredSymbol(declaration, cancellationToken) is not INamedTypeSymbol subject)
        {
            return false;
        }

        if (name == GetExtensionClassName(subject) || HasCompetingDescriptor(subject, value))
        {
            return false;
        }

        bool isAvailable = model
            .LookupSymbols(node.SpanStart, subject, name, includeReducedExtensionMethods: true)
            .IsEmpty;

        if (!isAvailable)
        {
            return false;
        }

        return await CanRenameAsync(context, node, subject, value, name)
            .ConfigureAwait(false);
    }

    private static async Task<bool> CanRenameAsync(CodeFixContext context, SyntaxNode node, INamedTypeSymbol subject, string value, string name)
    {
        string? memberName = node.FirstAncestorOrSelf<AttributeListSyntax>()?.Parent switch
        {
            PropertyDeclarationSyntax property => property.Identifier.ValueText,
            ParameterSyntax parameter => parameter.Identifier.ValueText,
            _ => default,
        };

        if (memberName == default)
        {
            return false;
        }

        IEnumerable<INamedTypeSymbol> derived = subject.IsSealed
            ? []
            : await SymbolFinder
                .FindDerivedClassesAsync(subject, context.Document.Project.Solution, cancellationToken: context.CancellationToken)
                .ConfigureAwait(false);

        INamedTypeSymbol[] affected = derived
            .Where(type => !IsPropertyHidden(type, subject, memberName))
            .ToArray();

        if (affected.Any(type => HasDerivedConflict(type, value, name)))
        {
            return false;
        }

        return !await HasFallbackReferencesAsync(context, affected.Prepend(subject), memberName)
            .ConfigureAwait(false);
    }

    private static async Task RegisterCapitalizationAsync(CodeFixContext context, SyntaxNode root, Diagnostic diagnostic, SyntaxNode node)
    {
        AttributeArgumentSyntax? argument = node.FirstAncestorOrSelf<AttributeArgumentSyntax>();

        if (argument?.Expression is not LiteralExpressionSyntax literal || !literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return;
        }

        string value = literal.Token.ValueText;

        if (!IsLowercaseDescriptor(value))
        {
            return;
        }

        string name = char.ToUpperInvariant(value[0]) + value.Substring(1);
        bool isAvailable = await IsNameAvailableAsync(context, node, value, name)
            .ConfigureAwait(false);

        if (!isAvailable)
        {
            return;
        }

        LiteralExpressionSyntax updated = SyntaxFactory
            .LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(name))
            .WithTriviaFrom(literal);

        var action = CodeAction.Create(
            string.Format(CapitalizeDescriptorTitle, name),
            _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(literal, updated))),
            "CapitalizeDescriptor");

        context.RegisterCodeFix(action, diagnostic);
    }

    private static void RegisterRemoval(CodeFixContext context, SyntaxNode root, Diagnostic diagnostic, AttributeSyntax attribute, AttributeListSyntax list)
    {
        var action = CodeAction.Create(
            string.Format(RemoveAttributeTitle, attribute.Name),
            token => RemoveAttributeAsync(context.Document, root, attribute, list, token),
            $"RemoveAttribute.{diagnostic.Id}");

        context.RegisterCodeFix(action, diagnostic);
    }

    private static async Task<Document> RemoveAttributeAsync(
        Document document,
        SyntaxNode root,
        AttributeSyntax attribute,
        AttributeListSyntax list,
        CancellationToken cancellationToken)
    {
        if (list.Attributes.Count > 1)
        {
            AttributeListSyntax updated = list
                .RemoveNode(attribute, SyntaxRemoveOptions.KeepExteriorTrivia)!
                .WithAdditionalAnnotations(Formatter.Annotation);

            return document.WithSyntaxRoot(root.ReplaceNode(list, updated));
        }

        SourceText text = await document
            .GetTextAsync(cancellationToken)
            .ConfigureAwait(false);

        var removal = new TextChange(GetRemovalSpan(list, text), string.Empty);

        return document.WithText(text.WithChanges(removal));
    }
}