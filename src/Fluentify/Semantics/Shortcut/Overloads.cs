namespace Fluentify.Semantics.Shortcut
{
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;

    /// <summary>
    /// Compares the ordered parameter types of shortcuts and generated property updates.
    /// </summary>
    internal sealed class Overloads
    {
        private readonly Compilation _compilation;
        private readonly List<(IPropertySymbol Symbol, Property Property)> _properties = new List<(IPropertySymbol, Property)>();
        private readonly List<(string Name, ITypeSymbol[] Types)> _reserved = new List<(string, ITypeSymbol[])>();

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
            return target is null || Add(name, new[] { GetBuilder(target) });
        }

        private static bool Matches(ITypeSymbol[] types, params ITypeSymbol[] signature)
        {
            return types.SequenceEqual(signature, SymbolEqualityComparer.Default);
        }

        private bool Add(string name, ITypeSymbol[] types)
        {
            if (_reserved.Any(entry => entry.Name == name && Matches(entry.Types, types)))
            {
                return false;
            }

            _reserved.Add((name, types));

            return true;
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
            IArrayTypeSymbol values = _compilation.CreateArrayTypeSymbol(element);

            if (Matches(types, values) || types.All(type => SymbolEqualityComparer.Default.Equals(type, element)))
            {
                return true;
            }

            ITypeSymbol factory = GetBuilder(element);

            return kind.Member.IsBuildable
                && !kind.Member.IsFrameworkType
                && (Matches(types, factory) || Matches(types, element, factory) || Matches(types, factory, values));
        }

        private bool MatchesUpdate(IPropertySymbol symbol, Property property, ITypeSymbol[] types)
        {
            if (property.Kind.Dictionary != default && Matches(types, symbol.Type))
            {
                return true;
            }

            if (property.Kind.Pattern != Pattern.Scalar)
            {
                return MatchesCollection(symbol, property.Kind, types);
            }

            ITypeSymbol builder = GetBuilder(symbol.Type);

            return Matches(types, symbol.Type)
                || (!property.Kind.Type.IsFrameworkType && (Matches(types, builder) || Matches(types, symbol.Type, builder)));
        }
    }
}