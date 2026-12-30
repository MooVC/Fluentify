namespace Fluentify.Semantics
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Fluentify.Semantics.Shortcut;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    internal static partial class IPropertySymbolExtensions
    {
        internal static IEnumerable<ISymbol> GetAttributeSources(
            this IPropertySymbol property,
            INamedTypeSymbol subject,
            CancellationToken cancellationToken)
        {
            foreach (INamedTypeSymbol type in GetDeclaringTypes(subject, property.ContainingType))
            {
                if (SymbolEqualityComparer.Default.Equals(type, property.ContainingType))
                {
                    yield return property;
                }

                foreach (IParameterSymbol parameter in GetPositionalParameters(type, property, cancellationToken))
                {
                    yield return parameter;
                }
            }
        }

        private static IEnumerable<INamedTypeSymbol> GetDeclaringTypes(INamedTypeSymbol subject, INamedTypeSymbol owner)
        {
            for (INamedTypeSymbol type = subject; type?.IsRecord == true; type = type.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(type, owner))
                {
                    break;
                }

                yield return type;
            }

            yield return owner;
        }

        private static IEnumerable<IParameterSymbol> GetPositionalParameters(
            INamedTypeSymbol type,
            IPropertySymbol property,
            CancellationToken cancellationToken)
        {
            if (!type.IsRecord)
            {
                return Array.Empty<IParameterSymbol>();
            }

            return type.InstanceConstructors
                .SelectMany(constructor => constructor.Parameters)
                .Where(parameter => parameter.Name == property.Name && !parameter.GetAttributes().IsEmpty)
                .Where(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type))
                .Where(parameter => IsPositionalParameter(parameter, property, cancellationToken));
        }

        private static bool HasMatchingUpdates(IParameterSymbol parameter, IPropertySymbol property)
        {
            INamedTypeSymbol owner = parameter.ContainingType;

            if (!owner.HasFluentify())
            {
                return true;
            }

            AttributeData attribute = parameter.GetAttribute(DescriptorAttributeGenerator.Name);
            string descriptor = property.GetDescriptor(attribute) ?? property.GetDefaultDescriptor();
            IEnumerable<IMethodSymbol> updates = Members.FindExportedUpdates(owner, descriptor);

            bool isHidden = parameter.HasAttribute(HideAttributeGenerator.Name) || ((ISymbol)property).HasAttribute(HideAttributeGenerator.Name);

            if (parameter.HasIgnore() || isHidden)
            {
                return !updates.Any(method => method.DeclaredAccessibility == Accessibility.Public);
            }

            if (attribute == default)
            {
                return true;
            }

            return MatchesExportedDescriptor(owner, property, attribute, descriptor, updates);
        }

        private static bool MatchesExportedDescriptor(
            INamedTypeSymbol owner,
            IPropertySymbol property,
            AttributeData attribute,
            string descriptor,
            IEnumerable<IMethodSymbol> updates)
        {
            string fallback = property.GetDefaultDescriptor();

            bool keepsDefaultSetter = descriptor != fallback && Members
                .FindExportedUpdates(owner, fallback)
                .Any(method => method.Parameters.Length >= 2);

            if (keepsDefaultSetter)
            {
                return false;
            }

            IEnumerable<string> options = attribute.NamedArguments
                .Select(argument => argument.Value.Value)
                .OfType<string>();

            return updates.Any() && options.All(name => Members
                .FindExportedUpdates(owner, name)
                .Any());
        }

        private static bool HasMatchingProperties(IMethodSymbol constructor)
        {
            IPropertySymbol[] properties = constructor.ContainingType
                .GetVisibleProperties()
                .ToArray();

            return constructor.Parameters.All(parameter => properties.Any(property =>
                !property.IsStatic && property.Name == parameter.Name && SymbolEqualityComparer.Default.Equals(property.Type, parameter.Type)));
        }

        private static bool IsCompilerGenerated(IMethodSymbol method)
        {
            return method
                .GetAttributes()
                .Any(attribute => attribute.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.CompilerGeneratedAttribute");
        }

        private static bool IsPositionalParameter(IParameterSymbol parameter, IPropertySymbol property, CancellationToken cancellationToken)
        {
            if (!parameter.DeclaringSyntaxReferences.IsEmpty)
            {
                return parameter.DeclaringSyntaxReferences.Any(reference =>
                    (reference.GetSyntax(cancellationToken) as ParameterSyntax)?.Parent?.Parent is RecordDeclarationSyntax);
            }

            var constructor = (IMethodSymbol)parameter.ContainingSymbol.OriginalDefinition;
            string signature = GetExportedPositionalSignature(constructor.ContainingType);

            if (signature != default)
            {
                IMethodSymbol primary = FindMarkedConstructor(constructor.ContainingType, signature);

                return SymbolEqualityComparer.Default.Equals(primary, constructor);
            }

            if (constructor.Parameters.Any(input => input.RefKind != RefKind.None))
            {
                return false;
            }

            IMethodSymbol[] deconstructors = GetDeconstructors(constructor.ContainingType);
            IMethodSymbol generated = deconstructors.FirstOrDefault(IsCompilerGenerated);

            if (generated != default)
            {
                return MatchesDeconstructor(constructor, generated, matchNames: true);
            }

            return HasMatchingProperties(constructor)
                && deconstructors.Any(method => MatchesDeconstructor(constructor, method, matchNames: false))
                && HasMatchingUpdates(parameter, property);
        }

        private static IMethodSymbol[] GetDeconstructors(INamedTypeSymbol owner)
        {
            return owner
                .GetMembers("Deconstruct")
                .OfType<IMethodSymbol>()
                .Where(method => method.ReturnsVoid && !method.IsStatic && method.Arity == 0)
                .Where(method => method.Parameters.All(output => output.RefKind == RefKind.Out))
                .ToArray();
        }

        private static string GetExportedPositionalSignature(INamedTypeSymbol owner)
        {
            return Members
                .FindExportedUpdates(owner)
                .SelectMany(method => method.GetAttributes())
                .Where(attribute => attribute.AttributeClass?.ToDisplayString() == "Fluentify.Internal.FluentUpdateAttribute")
                .SelectMany(attribute => attribute.NamedArguments)
                .Where(argument => argument.Key == InternalExtensionsGenerator.PositionalParameters)
                .Select(argument => argument.Value.Value as string)
                .FirstOrDefault();
        }

        private static IMethodSymbol FindMarkedConstructor(INamedTypeSymbol owner, string signature)
        {
            IMethodSymbol[] matches = owner.InstanceConstructors
                .Where(constructor => MatchesPositionalSignature(constructor, signature))
                .ToArray();

            if (matches.Length <= 1)
            {
                return matches.FirstOrDefault();
            }

            IMethodSymbol[] overloads = ResolveMarkedOverloads(owner, matches);

            if (overloads.Length == 1)
            {
                return overloads[0];
            }

            IMethodSymbol[] exactMatches = overloads
                .Where(constructor => InternalExtensionsGenerator.GetPositionalSignature(constructor) == signature)
                .ToArray();

            return exactMatches.Length == 1 ? exactMatches[0] : default;
        }

        private static bool MatchesPositionalSignature(IMethodSymbol constructor, string signature)
        {
            if (signature.StartsWith("M:", StringComparison.Ordinal))
            {
                return constructor.GetDocumentationCommentId() == signature;
            }

            if (InternalExtensionsGenerator.GetPositionalSignature(constructor) == signature)
            {
                return true;
            }

            return constructor.Parameters.Any(input => input.RefKind == RefKind.In)
                && InternalExtensionsGenerator.GetPositionalSignature(constructor, includeModifiers: false) == signature;
        }

        private static IMethodSymbol[] ResolveMarkedOverloads(INamedTypeSymbol owner, IMethodSymbol[] candidates)
        {
            IMethodSymbol[] declaredMatches = candidates
                .Where(constructor => constructor.Parameters.All(parameter => MatchesDeclaredMember(owner, parameter)))
                .ToArray();

            if (declaredMatches.Length == 1)
            {
                return declaredMatches;
            }

            IMethodSymbol[] matches = MatchDeconstructors(owner, declaredMatches.Length == 0 ? candidates : declaredMatches);

            if (matches.Length == 1)
            {
                return matches;
            }

            IMethodSymbol[] exportedMatches = matches
                .Where(HasExportedDescriptor)
                .ToArray();

            if (exportedMatches.Length == 1)
            {
                return exportedMatches;
            }

            IMethodSymbol[] propertyMatches = matches
                .Where(HasMatchingProperties)
                .ToArray();

            return propertyMatches.Length == 1 ? propertyMatches : matches;
        }

        private static bool HasExportedDescriptor(IMethodSymbol constructor)
        {
            INamedTypeSymbol owner = constructor.ContainingType;
            IEnumerable<IPropertySymbol> properties = owner.GetVisibleProperties();

            return constructor.Parameters.Any(parameter => properties.Any(property =>
                !property.IsStatic && property.Name == parameter.Name
                && SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type)
                && HasExportedDescriptor(owner, property, parameter)));
        }

        private static bool HasExportedDescriptor(INamedTypeSymbol owner, IPropertySymbol property, IParameterSymbol parameter)
        {
            AttributeData attribute = parameter.GetAttribute(DescriptorAttributeGenerator.Name);
            string descriptor = property.GetDescriptor(attribute);

            return descriptor != default
                && !parameter.HasIgnore()
                && MatchesExportedDescriptor(owner, property, attribute, descriptor, Members.FindExportedUpdates(owner, descriptor));
        }

        private static bool MatchesDeclaredMember(INamedTypeSymbol owner, IParameterSymbol parameter)
        {
            ISymbol member = owner
                .GetMembers(parameter.Name)
                .FirstOrDefault(candidate => !candidate.IsStatic && (candidate is IPropertySymbol || candidate is IFieldSymbol));

            ITypeSymbol type = (member as IPropertySymbol)?.Type ?? (member as IFieldSymbol)?.Type;

            return type == default || SymbolEqualityComparer.Default.Equals(type, parameter.Type);
        }

        private static IMethodSymbol[] MatchDeconstructors(INamedTypeSymbol owner, IMethodSymbol[] candidates)
        {
            IMethodSymbol[] deconstructors = GetDeconstructors(owner);
            IMethodSymbol[] generated = deconstructors
                .Where(IsCompilerGenerated)
                .ToArray();

            IMethodSymbol[] matches = candidates
                .Where(constructor => generated.Any(method => MatchesDeconstructor(constructor, method, matchNames: true)))
                .ToArray();

            if (matches.Length == 0)
            {
                matches = candidates
                    .Where(constructor => deconstructors.Any(method => MatchesDeconstructor(constructor, method, matchNames: false)))
                    .ToArray();
            }

            return matches.Length == 0 ? candidates : matches;
        }

        private static bool MatchesDeconstructor(IMethodSymbol constructor, IMethodSymbol deconstructor, bool matchNames)
        {
            if (constructor.Parameters.Length != deconstructor.Parameters.Length)
            {
                return false;
            }

            for (int index = 0; index < constructor.Parameters.Length; index++)
            {
                IParameterSymbol input = constructor.Parameters[index];
                IParameterSymbol output = deconstructor.Parameters[index];

                bool mismatch = !SymbolEqualityComparer.Default.Equals(input.Type, output.Type)
                    || (matchNames && input.Name != output.Name);

                if (mismatch)
                {
                    return false;
                }
            }

            return true;
        }
    }
}