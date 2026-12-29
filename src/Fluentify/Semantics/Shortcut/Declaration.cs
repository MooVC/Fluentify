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
        private Declaration(AttributeData attribute, string name, string configure, bool hasNamedValueMarker)
        {
            Attribute = attribute;
            Configure = configure;
            HasNamedValueMarker = hasNamedValueMarker;
            Name = name;
        }

        internal AttributeData Attribute { get; }

        internal string Configure { get; }

        internal bool HasNamedValueMarker { get; }

        internal string Name { get; }

        internal string NameError => Name is null ? InvalidName : default;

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

        private static string GetConfigurationName(AttributeData attribute)
        {
            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                if (argument.Key == "Configure")
                {
                    // An explicit null is invalid. Only an omitted Configure requests the parameterless overload.
                    return argument.Value.Value as string ?? string.Empty;
                }
            }

            return default;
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
            string name = GetShortcutName(attribute);
            string configure = GetConfigurationName(attribute);

            if (name is null || SymbolEqualityComparer.Default.Equals(owner.ContainingAssembly, compilation.Assembly))
            {
                return new Declaration(attribute, name, configure, hasNamedValueMarker: false);
            }

            // Metadata loses both the original nameof syntax and the distinction between record constructors.
            // Match the generated overload to recover the marker and skip parameters that never produced a shortcut.
            IMethodSymbol method = Members.FindExportedShortcut(owner, name, configure != default);

            if (method is null)
            {
                return default;
            }

            bool hasNamedValueMarker = method
                .GetAttributes()
                .Any(marker => marker.AttributeClass?.ToDisplayString() == "Fluentify.Internal.NamedValueAttribute");

            return new Declaration(attribute, name, configure, hasNamedValueMarker);
        }
    }
}