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
        private readonly ConcurrentDictionary<(string Name, int ParameterCount, string Extensions), INamedTypeSymbol[]> _receivers =
            new ConcurrentDictionary<(string, int, string), INamedTypeSymbol[]>();

        internal ConstructedSubjects(Compilation compilation, CancellationToken cancellationToken)
        {
            _compilation = compilation;

            _names = compilation.SyntaxTrees
                .SelectMany(tree => tree
                    .GetRoot(cancellationToken)
                    .DescendantNodes()
                    .OfType<SimpleNameSyntax>())
                .Where(IsPotentialCallOrType)
                .ToLookup(name => name.Identifier.ValueText, StringComparer.Ordinal);
        }

        internal IEnumerable<INamedTypeSymbol> Find(INamedTypeSymbol owner, (string Name, int ParameterCount) shortcut, CancellationToken cancellationToken)
        {
            return GetExplicitTypes(owner, cancellationToken)
                .Concat(GetReceivers((shortcut.Name, shortcut.ParameterCount, Members.GetExtensionClassName(owner)), cancellationToken))
                .Where(type => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, owner.OriginalDefinition))
                .Where(type => !type.IsUnboundGenericType && type.TypeKind != TypeKind.Error)
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        }

        private static IEnumerable<INamedTypeSymbol> GetHierarchy(INamedTypeSymbol receiver)
        {
            for (INamedTypeSymbol type = receiver; type != default; type = type.BaseType)
            {
                yield return type;
            }
        }

        private static bool IsPotentialCallOrType(SimpleNameSyntax name)
        {
            return name is GenericNameSyntax
                || name.Parent is MemberBindingExpressionSyntax
                || (name.Parent is MemberAccessExpressionSyntax access && access.Name == name)
                || (name.Parent is InvocationExpressionSyntax invocation && invocation.Expression == name);
        }

        private static bool MatchesArity(SimpleNameSyntax name, int count)
        {
            InvocationExpressionSyntax invocation = name.Parent as InvocationExpressionSyntax ?? name.Parent?.Parent as InvocationExpressionSyntax;

            if (invocation == default)
            {
                return true;
            }

            int arguments = invocation.ArgumentList.Arguments.Count;

            return arguments == count || arguments == count + 1;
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

        private IEnumerable<INamedTypeSymbol> GetReceivers(
            (string Name, int ParameterCount, string Extensions) shortcut,
            CancellationToken cancellationToken)
        {
            return _receivers.GetOrAdd(shortcut, key => _names[key.Name]
                .Where(name => MatchesArity(name, key.ParameterCount))
                .GroupBy(name => name.SyntaxTree)
                .SelectMany(group => new ReceiverTypes(_compilation.GetSemanticModel(group.Key), key.Extensions, cancellationToken)
                    .Find(group))
                .SelectMany(GetHierarchy)
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
                .ToArray());
        }
    }
}