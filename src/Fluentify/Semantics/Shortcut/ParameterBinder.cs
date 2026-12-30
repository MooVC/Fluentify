namespace Fluentify.Semantics.Shortcut
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;
    using static Fluentify.Semantics.Shortcut.ParameterBinder_Resources;
    using ShortcutModel = Fluentify.Model.Shortcut;

    /// <summary>
    /// Resolves the ordered property names on a collection shortcut against its element type.
    /// </summary>
    internal sealed class ParameterBinder
    {
        private readonly CancellationToken _cancellationToken;
        private readonly Compilation _compilation;

        internal ParameterBinder(Compilation compilation, CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;
            _compilation = compilation;
        }

        internal bool TryBind(
            Declaration declaration,
            IPropertySymbol property,
            Property model,
            out (ShortcutModel Shortcut, ITypeSymbol[] Types) binding,
            out string error)
        {
            binding = default;
            bool validDeclaration = declaration.Attribute.ConstructorArguments.Length == 1
                && declaration.Configure is null
                && !declaration.Parameters.IsDefaultOrEmpty;

            if (!validDeclaration)
            {
                error = ParametersRequired;

                return false;
            }

            if (!(GetElement(property, model) is INamedTypeSymbol element))
            {
                error = CollectionRequired;

                return false;
            }

            var parameters = new Property[declaration.Parameters.Length];
            var types = new ITypeSymbol[parameters.Length];
            error = BindProperties(declaration, element, parameters, types);

            if (error != default)
            {
                return false;
            }

            var shortcut = new ShortcutModel
            {
                ElementExtensions = GetExtensionClass(element),
                Name = declaration.Name,
                Parameters = parameters,
            };

            binding = (shortcut, types);

            return true;
        }

        private static IPropertySymbol FindProperty(INamedTypeSymbol element, string name)
        {
            for (INamedTypeSymbol type = element; type != default; type = type.BaseType)
            {
                IPropertySymbol property = type
                    .GetMembers(name)
                    .OfType<IPropertySymbol>()
                    .FirstOrDefault();

                if (property != default)
                {
                    return property;
                }
            }

            return default;
        }

        private static string GetExtensionClass(INamedTypeSymbol element)
        {
            string qualifier = element.ContainingNamespace.IsGlobalNamespace
                ? "global::"
                : element.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ".";

            return qualifier + Members.GetExtensionClassName(element);
        }

        private INamedTypeSymbol GetElement(IPropertySymbol property, Property model)
        {
            bool supportsBuilder = model != default
                && model.Kind.Pattern != Pattern.Scalar
                && model.Kind.Member.IsBuildable
                && !model.Kind.Member.IsFrameworkType
                && !property.HasSkipAutoInitialization();

            if (!supportsBuilder)
            {
                return default;
            }

            var element = property.GetElementType(model.Kind.Type.IsBuildable, out _) as INamedTypeSymbol;

            bool hasUpdates = element?.HasFluentify() == true
                && (element.IsRecord || element.HasAccessibleParameterlessConstructor(_compilation));

            return hasUpdates ? element : default;
        }

        private string BindProperties(Declaration declaration, INamedTypeSymbol element, Property[] parameters, ITypeSymbol[] types)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);

            for (int index = 0; index < parameters.Length; index++)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                string name = declaration.Parameters[index];

                if (string.IsNullOrWhiteSpace(name) || !names.Add(name))
                {
                    return UniqueNamesRequired;
                }

                IPropertySymbol symbol = FindProperty(element, name);
                Property parameter = GetParameter(element, symbol);

                if (parameter is null)
                {
                    return string.Format(InvalidProperty, name, element.ToDisplayString());
                }

                parameters[index] = parameter;
                types[index] = symbol.Type;
            }

            return default;
        }

        private Property GetParameter(INamedTypeSymbol element, IPropertySymbol symbol)
        {
            bool accessible = symbol != default
                && symbol.IsMutable()
                && _compilation.IsSymbolAccessibleWithin(symbol, _compilation.Assembly);

            if (!accessible)
            {
                return default;
            }

            IPropertySymbol definition = element.IsGenericType ? FindProperty(element.OriginalDefinition, symbol.Name) : symbol;
            var property = symbol.ToProperty(_compilation, _cancellationToken, definition);
            bool sameAssembly = SymbolEqualityComparer.Default.Equals(element.ContainingAssembly, _compilation.Assembly);

            bool supported = !property.IsIgnored
                && property.Kind.Pattern == Pattern.Scalar
                && (!property.IsHidden || sameAssembly);

            return supported ? property : default;
        }
    }
}