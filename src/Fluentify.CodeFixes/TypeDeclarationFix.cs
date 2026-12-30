namespace Fluentify.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;
using static Fluentify.CodeFixes.TypeDeclarationFix_Resources;

internal static class TypeDeclarationFix
{
    internal static void RegisterFluentifyAttribute(CodeFixContext context, SyntaxNode root, Diagnostic diagnostic, AttributeSyntax attribute)
    {
        TypeDeclarationSyntax? subject = attribute.FirstAncestorOrSelf<TypeDeclarationSyntax>();

        if (subject is not ClassDeclarationSyntax && !subject.IsKind(SyntaxKind.RecordDeclaration))
        {
            return;
        }

        string title = string.Format(AddFluentifyTitle, subject.Identifier.Text);

        var action = CodeAction.Create(
            title,
            _ => Task.FromResult(AddFluentifyAttribute(context.Document, root, subject)),
            "AddFluentifyAttribute");

        context.RegisterCodeFix(action, diagnostic);
    }

    internal static void RegisterPartialRecord(CodeFixContext context, SyntaxNode root, Diagnostic diagnostic)
    {
        RecordDeclarationSyntax? record = root
            .FindNode(diagnostic.Location.SourceSpan)
            .FirstAncestorOrSelf<RecordDeclarationSyntax>();

        if (record == default || HasParameterlessConstructor(record))
        {
            return;
        }

        TypeDeclarationSyntax[] declarations = record
            .AncestorsAndSelf()
            .OfType<TypeDeclarationSyntax>()
            .Where(type => !type.Modifiers.Any(SyntaxKind.PartialKeyword))
            .ToArray();

        string title = declarations.Length > 1 ? MakeNestedRecordPartialTitle : MakeRecordPartialTitle;

        var action = CodeAction.Create(
            title,
            _ => Task.FromResult(MakePartial(context.Document, root, declarations)),
            "MakeRecordPartial");

        context.RegisterCodeFix(action, diagnostic);
    }

    private static Document AddFluentifyAttribute(Document document, SyntaxNode root, TypeDeclarationSyntax subject)
    {
        NameSyntax name = SyntaxFactory
            .ParseName("global::Fluentify.FluentifyAttribute")
            .WithAdditionalAnnotations(Simplifier.Annotation);

        AttributeListSyntax attributes = SyntaxFactory
            .AttributeList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Attribute(name)))
            .WithTrailingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed)
            .WithAdditionalAnnotations(Formatter.Annotation);

        TypeDeclarationSyntax updated = subject
            .WithoutLeadingTrivia()
            .AddAttributeLists(attributes)
            .WithLeadingTrivia(subject.GetLeadingTrivia());

        return document.WithSyntaxRoot(root.ReplaceNode(subject, updated));
    }

    private static TypeDeclarationSyntax AddPartialModifier(TypeDeclarationSyntax declaration)
    {
        SyntaxToken keyword = declaration.Keyword;
        SyntaxToken modifier = SyntaxFactory.Token(keyword.LeadingTrivia, SyntaxKind.PartialKeyword, SyntaxFactory.TriviaList(SyntaxFactory.Space));

        return declaration
            .WithKeyword(keyword.WithLeadingTrivia(SyntaxFactory.TriviaList()))
            .AddModifiers(modifier);
    }

    private static bool HasParameterlessConstructor(RecordDeclarationSyntax record)
    {
        return record.Members
            .OfType<ConstructorDeclarationSyntax>()
            .Any(constructor => constructor.ParameterList.Parameters.Count == 0 && !constructor.Modifiers.Any(SyntaxKind.StaticKeyword));
    }

    private static Document MakePartial(Document document, SyntaxNode root, TypeDeclarationSyntax[] declarations)
    {
        SyntaxNode updated = root.ReplaceNodes(declarations, (_, declaration) => AddPartialModifier(declaration));

        return document.WithSyntaxRoot(updated);
    }
}