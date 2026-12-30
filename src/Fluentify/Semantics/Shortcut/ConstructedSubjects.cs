namespace Fluentify.Semantics.Shortcut
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    /// <summary>
    /// Finds the type arguments used together on a subject, including receivers whose type is inferred.
    /// </summary>
    internal sealed class ConstructedSubjects
    {
        private readonly Compilation _compilation;
        private readonly ILookup<string, SimpleNameSyntax> _names;
        private readonly ConcurrentDictionary<string, INamedTypeSymbol[]> _receivers = new ConcurrentDictionary<string, INamedTypeSymbol[]>(StringComparer.Ordinal);

        internal ConstructedSubjects(Compilation compilation, CancellationToken cancellationToken)
        {
            _compilation = compilation;

            _names = compilation.SyntaxTrees
                .SelectMany(tree => tree
                    .GetRoot(cancellationToken)
                    .DescendantNodes()
                    .OfType<SimpleNameSyntax>())
                .Where(name => name is GenericNameSyntax || GetReceiver(name) != default)
                .ToLookup(name => name.Identifier.ValueText, StringComparer.Ordinal);
        }

        internal IEnumerable<INamedTypeSymbol> Find(INamedTypeSymbol owner, string descriptor, CancellationToken cancellationToken)
        {
            return GetExplicitTypes(owner, cancellationToken)
                .Concat(GetReceivers(descriptor, cancellationToken))
                .Where(type => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, owner.OriginalDefinition))
                .Where(IsClosed)
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        }

        private static IEnumerable<INamedTypeSymbol> GetHierarchy(INamedTypeSymbol receiver)
        {
            for (INamedTypeSymbol type = receiver; type != default; type = type.BaseType)
            {
                yield return type;
            }
        }

        private static ExpressionSyntax GetReceiver(SimpleNameSyntax name)
        {
            if (name.Parent is MemberAccessExpressionSyntax access && access.Name == name)
            {
                return access.Expression;
            }

            return name.Parent is MemberBindingExpressionSyntax binding
                ? binding.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>()?.Expression
                : default;
        }

        private static bool IsClosed(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol array)
            {
                return IsClosed(array.ElementType);
            }

            if (type is INamedTypeSymbol named)
            {
                return !named.IsUnboundGenericType
                    && named.TypeKind != TypeKind.Error
                    && (named.ContainingType == default || IsClosed(named.ContainingType))
                    && named.TypeArguments.All(IsClosed);
            }

            return type.TypeKind != TypeKind.TypeParameter;
        }

        private IEnumerable<INamedTypeSymbol> GetExplicitTypes(INamedTypeSymbol owner, CancellationToken cancellationToken)
        {
            return _names[owner.Name]
                .OfType<GenericNameSyntax>()
                .Where(name => name.Arity == owner.Arity)
                .Select(name => _compilation
                    .GetSemanticModel(name.SyntaxTree)
                    .GetSymbolInfo(name, cancellationToken)
                    .Symbol)
                .OfType<INamedTypeSymbol>();
        }

        private IEnumerable<INamedTypeSymbol> GetReceivers(string descriptor, CancellationToken cancellationToken)
        {
            return _receivers.GetOrAdd(descriptor, key => _names[key]
                .Select(GetReceiver)
                .Where(receiver => receiver != default)
                .Select(receiver => _compilation
                    .GetSemanticModel(receiver.SyntaxTree)
                    .GetTypeInfo(receiver, cancellationToken)
                    .Type)
                .OfType<INamedTypeSymbol>()
                .SelectMany(GetHierarchy)
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
                .ToArray());
        }
    }
}