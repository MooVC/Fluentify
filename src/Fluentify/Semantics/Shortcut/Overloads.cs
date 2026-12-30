namespace Fluentify.Semantics.Shortcut
{
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;

    /// <summary>
    /// Compares the ordered parameter types of shortcuts and generated property updates.
    /// </summary>
    internal sealed class Overloads
    {
        private readonly Compilation _compilation;
        private readonly List<(IPropertySymbol Symbol, Property Property)> _properties = new List<(IPropertySymbol, Property)>();
        private readonly List<(string Name, ITypeSymbol[] Types, ITypeSymbol BuilderTarget)> _reserved = new List<(string, ITypeSymbol[], ITypeSymbol)>();

        internal Overloads(Compilation compilation)
        {
            _compilation = compilation;
        }

        internal bool HasUpdate(string name)
        {
            return _properties.Any(entry => entry.Property.Descriptor == name
                || entry.Property.ClearDescriptor == name
                || entry.Property.RemoveDescriptor == name
                || entry.Property.ReplaceDescriptor == name
                || entry.Property.SetDescriptor == name
                || entry.Property.Shortcuts.Any(shortcut => shortcut.Name == name));
        }

        internal void Register(IPropertySymbol symbol, Property property)
        {
            _properties.Add((symbol, property));
        }

        internal bool TryReserve(string name, ITypeSymbol[] types)
        {
            bool conflicts = _properties.Any(entry => entry.Property.Descriptor == name && MatchesUpdate(entry.Symbol, entry.Property, types));

            return !conflicts && Add(name, types);
        }

        internal bool TryReserveBuilder(string name, ITypeSymbol target)
        {
            return target is null || Add(name, new[] { GetBuilder(target) }, target);
        }

        private static bool HasBuilderSignature(ITypeSymbol type, ITypeSymbol target)
        {
            IMethodSymbol invoke = (type as INamedTypeSymbol)?.DelegateInvokeMethod;

            return invoke != default
                && invoke.RefKind == RefKind.None
                && invoke.Parameters.Length == 1
                && invoke.Parameters[0].RefKind == RefKind.None
                && SymbolEqualityComparer.Default.Equals(invoke.Parameters[0].Type, target)
                && SymbolEqualityComparer.Default.Equals(invoke.ReturnType, target);
        }

        private static bool MatchesBuilder(ITypeSymbol[] types, ITypeSymbol target)
        {
            return target != default && types.Length == 1 && HasBuilderSignature(types[0], target);
        }

        private bool Add(string name, ITypeSymbol[] types, ITypeSymbol builderTarget = default)
        {
            bool conflicts = _reserved.Any(entry => entry.Name == name
                && (entry.Types.SequenceEqual(types, SymbolEqualityComparer.Default)
                    || MatchesBuilder(types, entry.BuilderTarget)
                    || MatchesBuilder(entry.Types, builderTarget)));

            if (conflicts)
            {
                return false;
            }

            _reserved.Add((name, types, builderTarget));

            return true;
        }

        private bool CanPass(ITypeSymbol argument, ITypeSymbol parameter)
        {
            return _compilation.ClassifyConversion(argument, parameter).IsImplicit;
        }

        private bool CanPassBuilder(ITypeSymbol argument, ITypeSymbol target)
        {
            return HasBuilderSignature(argument, target)
                || (GetBuilder(target) is ITypeSymbol builder && CanPass(argument, builder));
        }

        private ITypeSymbol GetBuilder(ITypeSymbol type)
        {
            return _compilation
                .GetTypeByMetadataName("System.Func`2")
                ?.Construct(type, type);
        }

        private bool MatchesCollection(IPropertySymbol symbol, Kind kind, ITypeSymbol[] types)
        {
            ITypeSymbol element = symbol.GetElementType(kind.Type.IsBuildable, out _);

            if (MatchesValues(types, element))
            {
                return true;
            }

            bool supportsBuilder = kind.Member.IsBuildable && !kind.Member.IsFrameworkType;

            return supportsBuilder
                && (MatchesInstanceBuilder(types, element) || (CanPassBuilder(types[0], element) && MatchesValues(types, element, start: 1)));
        }

        private bool MatchesInstanceBuilder(ITypeSymbol[] types, ITypeSymbol target)
        {
            return types.Length == 2 && CanPass(types[0], target) && CanPassBuilder(types[1], target);
        }

        private bool MatchesUpdate(IPropertySymbol symbol, Property property, ITypeSymbol[] types)
        {
            if (property.SupportsValueUpdate && types.Length == 1 && CanPass(types[0], symbol.Type))
            {
                return true;
            }

            if (property.Kind.Pattern != Pattern.Scalar)
            {
                return MatchesCollection(symbol, property.Kind, types);
            }

            return !property.Kind.Type.IsFrameworkType
                && (MatchesInstanceBuilder(types, symbol.Type) || (types.Length == 1 && CanPassBuilder(types[0], symbol.Type)));
        }

        private bool MatchesValues(ITypeSymbol[] types, ITypeSymbol element, int start = 0)
        {
            bool passesArray = types.Length == start + 1 && CanPass(types[start], _compilation.CreateArrayTypeSymbol(element));

            return passesArray || types
                .Skip(start)
                .All(type => CanPass(type, element));
        }
    }
}