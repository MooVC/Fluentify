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
            Name = GetShortcutName(attribute);
            Parameters = ImmutableArray<string>.Empty;

            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                if (argument.Key == "Configure")
                {
                    SpecifiesConfigure = true;
                    Configure = argument.Value.Value as string;
                }
                else if (argument.Key == "Parameters")
                {
                    SpecifiesParameters = true;
                    Parameters = GetParameters(argument.Value);
                }
            }
        }

        internal AttributeData Attribute { get; }

        internal string Configure { get; }

        internal bool HasNamedValueMarker { get; private set; }

        internal string Name { get; }

        internal string NameError => Name is null ? InvalidName : default;

        internal bool OmitsValue => Attribute.ConstructorArguments.Length == 1;

        internal ImmutableArray<string> Parameters { get; }

        internal bool SpecifiesConfigure { get; }

        internal bool SpecifiesParameters { get; }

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

            bool declaredInCurrentAssembly = SymbolEqualityComparer.Default.Equals(owner.ContainingAssembly, compilation.Assembly);

            if (declaration.Name == default || declaredInCurrentAssembly)
            {
                return declaration;
            }

            // Compiled attributes lose the original nameof syntax and record constructor context.
            IMethodSymbol exportedShortcut = Members.FindExportedShortcut(owner, declaration);

            if (exportedShortcut == default)
            {
                return default;
            }

            declaration.HasNamedValueMarker = exportedShortcut
                .GetAttributes()
                .Any(marker => marker.AttributeClass?.ToDisplayString() == "Fluentify.Internal.NamedValueAttribute");

            return declaration;
        }
    }
}