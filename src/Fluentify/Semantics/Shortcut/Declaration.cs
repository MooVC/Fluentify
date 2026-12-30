namespace Fluentify.Semantics.Shortcut
{
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.Linq;
    using System.Threading;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using static Fluentify.Semantics.Shortcut.Declaration_Resources;

    /// <summary>
    /// Reads a shortcut declared on a property or a positional record parameter, including inherited declarations.
    /// </summary>
    internal sealed class Declaration
    {
        private Declaration(AttributeData attribute)
        {
            Attribute = attribute;
            IsCollection = attribute.ConstructorArguments.Length == 1;
            Name = GetShortcutName(attribute);
            Parameters = ImmutableArray<string>.Empty;

            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                if (argument.Key == "Configure")
                {
                    // An explicit null is invalid. Only an omitted Configure requests the parameterless overload.
                    Configure = argument.Value.Value as string ?? string.Empty;
                }
                else if (argument.Key == "Parameters")
                {
                    IsCollection = true;
                    Parameters = GetParameters(argument.Value);
                }
            }
        }

        internal AttributeData Attribute { get; }

        internal string Configure { get; }

        internal bool HasNamedValueMarker { get; private set; }

        internal bool IsCollection { get; }

        internal string Name { get; }

        internal string NameError => Name is null ? InvalidName : default;

        internal ImmutableArray<string> Parameters { get; }

        internal static IEnumerable<Declaration> Find(
            INamedTypeSymbol subject,
            IPropertySymbol property,
            Compilation compilation,
            CancellationToken cancellationToken)
        {
            foreach ((INamedTypeSymbol owner, AttributeData attribute) in GetAttributes(subject, property, cancellationToken))
            {
                if (attribute.AttributeClass?.ToDisplayString() != "Fluentify.ShortcutAttribute")
                {
                    continue;
                }

                cancellationToken.ThrowIfCancellationRequested();

                if (Read(owner, attribute, compilation) is Declaration declaration)
                {
                    yield return declaration;
                }
            }
        }

        private static IEnumerable<(INamedTypeSymbol Owner, AttributeData Attribute)> GetAttributes(
            INamedTypeSymbol subject,
            IPropertySymbol property,
            CancellationToken cancellationToken)
        {
            foreach (AttributeData attribute in property.GetAttributes())
            {
                yield return (property.ContainingType, attribute);
            }

            for (INamedTypeSymbol type = subject; type?.IsRecord == true; type = type.BaseType)
            {
                IEnumerable<AttributeData> attributes = type.InstanceConstructors
                    .SelectMany(constructor => constructor.Parameters)
                    .Where(parameter => MatchesProperty(parameter, property, cancellationToken))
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

        private static ImmutableArray<string> GetParameters(TypedConstant argument)
        {
            if (argument.IsNull || argument.Kind != TypedConstantKind.Array)
            {
                return ImmutableArray<string>.Empty;
            }

            return argument.Values
                .Select(value => value.Value as string)
                .ToImmutableArray();
        }

        private static string GetShortcutName(AttributeData attribute)
        {
            ImmutableArray<TypedConstant> arguments = attribute.ConstructorArguments;

            if (arguments.IsEmpty || !(arguments[0].Value is string name))
            {
                return default;
            }

            bool isValidName = SyntaxFacts.IsValidIdentifier(name)
                && DescriptorAttributeGenerator.Pattern.IsMatch(name);

            return isValidName ? name : default;
        }

        private static bool MatchesProperty(IParameterSymbol parameter, IPropertySymbol property, CancellationToken cancellationToken)
        {
            bool matchesProperty = parameter.Name == property.Name
                && !parameter.GetAttributes().IsEmpty
                && SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type);

            if (!matchesProperty)
            {
                return false;
            }

            return parameter.DeclaringSyntaxReferences.IsEmpty || parameter.DeclaringSyntaxReferences.Any(reference =>
                (reference.GetSyntax(cancellationToken) as ParameterSyntax)?.Parent?.Parent is RecordDeclarationSyntax);
        }

        private static Declaration Read(INamedTypeSymbol owner, AttributeData attribute, Compilation compilation)
        {
            var declaration = new Declaration(attribute);

            if (declaration.Name is null || SymbolEqualityComparer.Default.Equals(owner.ContainingAssembly, compilation.Assembly))
            {
                return declaration;
            }

            // Metadata loses both the original nameof syntax and the distinction between record constructors.
            // Match the generated overload to recover the marker and skip parameters that never produced a shortcut.
            IMethodSymbol method = Members.FindExportedShortcut(owner, declaration);

            if (method is null)
            {
                return default;
            }

            declaration.HasNamedValueMarker = method
                .GetAttributes()
                .Any(marker => marker.AttributeClass?.ToDisplayString() == "Fluentify.Internal.NamedValueAttribute");

            return declaration;
        }
    }
}