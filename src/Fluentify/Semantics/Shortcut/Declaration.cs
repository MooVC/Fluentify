namespace Fluentify.Semantics.Shortcut
{
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.Linq;
    using System.Threading;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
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
            foreach (ISymbol source in property.GetAttributeSources(subject, cancellationToken))
            {
                foreach (AttributeData attribute in source.GetAttributes())
                {
                    yield return (source.ContainingType, attribute);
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