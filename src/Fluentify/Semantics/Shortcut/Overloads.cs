namespace Fluentify.Semantics.Shortcut
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;

    /// <summary>
    /// Compares the ordered parameter types of shortcuts and generated property updates.
    /// </summary>
    internal sealed class Overloads
    {
        private static readonly SpecialType[] _numericTargets =
        {
            SpecialType.System_Int32,
            SpecialType.System_UInt32,
            SpecialType.System_Int64,
            SpecialType.System_UInt64,
            SpecialType.System_Single,
            SpecialType.System_Double,
            SpecialType.System_Decimal,
            SpecialType.System_Int16,
            SpecialType.System_UInt16,
            SpecialType.System_Byte,
            SpecialType.System_SByte,
            SpecialType.System_Char,
        };

        private readonly CancellationToken _cancellationToken;
        private readonly Compilation _compilation;
        private readonly List<(IPropertySymbol Symbol, Property Property)> _properties = new List<(IPropertySymbol, Property)>();
        private readonly List<(string Name, ITypeSymbol[] Types, ITypeSymbol BuilderTarget)> _reserved = new List<(string, ITypeSymbol[], ITypeSymbol)>();

        internal Overloads(Compilation compilation, CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;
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

        private static bool AcceptsNull(ITypeSymbol type)
        {
            return type.IsReferenceType || type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
        }

        private static IEnumerable<ITypeSymbol> GetConversionTargets(ITypeSymbol[] values)
        {
            return values
                .SelectMany(value => value.GetMembers(WellKnownMemberNames.ImplicitConversionName))
                .OfType<IMethodSymbol>()
                .Select(method => method.ReturnType)
                .Where(type => type.IsValueType);
        }

        private static ITypeSymbol GetUnderlyingType(ITypeSymbol type)
        {
            return type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
                ? ((INamedTypeSymbol)type).TypeArguments[0]
                : type;
        }

        private static bool AcceptsIntegerConstant(ITypeSymbol source, ITypeSymbol destination)
        {
            switch (source.SpecialType)
            {
                case SpecialType.System_Int32:
                    return destination.TypeKind == TypeKind.Enum || AcceptsNarrowedInt32(destination.SpecialType);
                case SpecialType.System_Int64:
                    return destination.SpecialType == SpecialType.System_UInt64;
                default:
                    return false;
            }
        }

        private static bool AcceptsNarrowedInt32(SpecialType type)
        {
            switch (type)
            {
                case SpecialType.System_Byte:
                case SpecialType.System_SByte:
                case SpecialType.System_Int16:
                case SpecialType.System_UInt16:
                case SpecialType.System_UInt32:
                case SpecialType.System_UInt64:
                    return true;
                default:
                    return false;
            }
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

        private bool CanAcceptIntegerLiteral(ITypeSymbol type)
        {
            ITypeSymbol integer = _compilation.GetSpecialType(SpecialType.System_Int32);

            return AcceptsIntegerConstant(integer, type) || CanPass(integer, type);
        }

        private bool CanCloseOver(ITypeParameterSymbol parameter, ITypeSymbol argument)
        {
            if (argument.IsRefLikeType || (parameter.HasUnmanagedTypeConstraint && !argument.IsUnmanagedType))
            {
                return false;
            }

            if (parameter.HasValueTypeConstraint && AcceptsNull(argument))
            {
                return false;
            }

            if (parameter.HasReferenceTypeConstraint && argument.IsValueType)
            {
                return false;
            }

            return parameter.ConstraintTypes
                .Select(constraint => Substitute(constraint, parameter, argument))
                .All(constraint => CanPass(argument, constraint));
        }

        private bool CanPassConstructed(ITypeSymbol argument, INamedTypeSymbol parameter)
        {
            return parameter.TypeArguments
                .OfType<ITypeParameterSymbol>()
                .Where(generic => CanCloseOver(generic, argument))
                .Any(generic => CanPass(argument, Substitute(parameter, generic, argument)));
        }

        private bool CanRedirectValue(ITypeSymbol argument, ITypeSymbol parameter, bool includeNull = false)
        {
            if (CanPass(argument, parameter))
            {
                return true;
            }

            if (parameter is ITypeParameterSymbol generic)
            {
                return CanCloseOver(generic, argument)
                    || (argument.IsValueType && CanCloseOver(generic, _compilation.GetSpecialType(SpecialType.System_Object)));
            }

            if (parameter is INamedTypeSymbol named && CanPassConstructed(argument, named))
            {
                return true;
            }

            return CanRedirectLiteral(argument, parameter, includeNull);
        }

        private bool CanRedirectLiteral(ITypeSymbol shortcut, ITypeSymbol existing, bool includeNull)
        {
            ITypeSymbol source = GetUnderlyingType(shortcut);
            ITypeSymbol destination = GetUnderlyingType(existing);

            if (AcceptsIntegerConstant(source, destination))
            {
                return true;
            }

            if (existing.SpecialType == SpecialType.System_Int32 || CanPass(existing, shortcut))
            {
                return false;
            }

            bool ambiguousNull = includeNull && AcceptsNull(shortcut) && AcceptsNull(existing);

            return ambiguousNull || (CanAcceptIntegerLiteral(source) && CanAcceptIntegerLiteral(destination));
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

        private bool MatchesCollection(IPropertySymbol symbol, Property property, ITypeSymbol[] types)
        {
            Kind kind = property.Kind;
            ITypeSymbol element = symbol.GetElementType(kind.Type.IsBuildable, out _);
            bool supportsBuilder = kind.Member.IsBuildable && !kind.Member.IsFrameworkType;
            bool checkNull = !supportsBuilder && kind.Dictionary == default && element.TypeKind != TypeKind.TypeParameter;

            if (MatchesValues(types, element, property.Descriptor, checkNull))
            {
                return true;
            }

            return supportsBuilder
                && (MatchesInstanceBuilder(types, element) || (CanPassBuilder(types[0], element) && MatchesValues(types, element, property.Descriptor, checkNull, start: 1)));
        }

        private bool MatchesInstanceBuilder(ITypeSymbol[] types, ITypeSymbol target)
        {
            return types.Length == 2 && CanPass(types[0], target) && CanPassBuilder(types[1], target);
        }

        private bool MatchesSetter(IPropertySymbol symbol, Property property, ITypeSymbol argument)
        {
            if (property.SupportsValueUpdate)
            {
                return CanRedirectValue(argument, symbol.Type, includeNull: true);
            }

            return property.Kind.Dictionary != default && _compilation.ClassifyConversion(argument, symbol.Type).IsIdentity;
        }

        private bool MatchesUpdate(IPropertySymbol symbol, Property property, ITypeSymbol[] types)
        {
            if (types.Length == 1 && MatchesSetter(symbol, property, types[0]))
            {
                return true;
            }

            if (property.Kind.Pattern != Pattern.Scalar)
            {
                return MatchesCollection(symbol, property, types);
            }

            return !property.Kind.Type.IsFrameworkType
                && (MatchesInstanceBuilder(types, symbol.Type) || (types.Length == 1 && CanPassBuilder(types[0], symbol.Type)));
        }

        private bool MatchesValues(ITypeSymbol[] types, ITypeSymbol element, string descriptor, bool checkNull, int start = 0)
        {
            if (types.Length == start + 1)
            {
                IArrayTypeSymbol array = _compilation.CreateArrayTypeSymbol(element);
                bool nullableStructArgument = element.TypeKind == TypeKind.TypeParameter
                    && element.IsValueType
                    && types[start].OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

                return CanRedirectValue(types[start], array, checkNull || nullableStructArgument)
                    || MatchesElement(types[start], element);
            }

            if (element is ITypeParameterSymbol parameter && parameter.HasValueTypeConstraint)
            {
                return MatchesCommonValueType(types.Skip(start), parameter, (descriptor, types.Length));
            }

            return types
                .Skip(start)
                .All(type => MatchesElement(type, element, checkNull));
        }

        private bool MatchesCommonValueType(IEnumerable<ITypeSymbol> types, ITypeParameterSymbol parameter, (string Name, int ParameterCount) shortcut)
        {
            ITypeSymbol[] values = types.ToArray();

            bool MatchesTarget(ITypeSymbol candidate) => CanCloseOver(parameter, candidate)
                && values.All(value => CanRedirectValue(value, candidate));

            return values.Length == 0
                || values.Any(MatchesTarget)
                || _numericTargets.Any(type => MatchesTarget(_compilation.GetSpecialType(type)))
                || GetConversionTargets(values)
                    .Any(MatchesTarget)
                || MatchesConversionTarget(values, parameter, shortcut, MatchesTarget);
        }

        private bool MatchesConversionTarget(
            ITypeSymbol[] values,
            ITypeParameterSymbol parameter,
            (string Name, int ParameterCount) shortcut,
            Func<ITypeSymbol, bool> matchesTarget)
        {
            var targets = ConversionTargets.For(_compilation, _cancellationToken);

            return targets
                .FindCommon(values, (value, candidate) => CanRedirectValue(value, candidate), _cancellationToken)
                .Any(matchesTarget)
                || targets
                    .FindSubjects(parameter.ContainingType, shortcut, _cancellationToken)
                    .Any(subject => MatchesConstructedSubject(subject, parameter, values));
        }

        private bool MatchesConstructedSubject(INamedTypeSymbol subject, ITypeParameterSymbol parameter, ITypeSymbol[] values)
        {
            ITypeSymbol target = subject.TypeArguments[parameter.Ordinal];

            ITypeSymbol Resolve(ITypeParameterSymbol item) => SymbolEqualityComparer.Default.Equals(item.ContainingType, subject.OriginalDefinition)
                ? subject.TypeArguments[item.Ordinal]
                : item;

            bool CanConvert(ITypeSymbol value)
            {
                ITypeSymbol argument = Substitute(value, Resolve);

                return CanPass(argument, target) || CanRedirectLiteral(argument, target, includeNull: false);
            }

            return target.IsValueType && !target.IsRefLikeType && values.All(CanConvert);
        }

        private bool MatchesElement(ITypeSymbol argument, ITypeSymbol element, bool includeNull = false)
        {
            return CanRedirectValue(argument, element, includeNull)
                || (argument is ITypeParameterSymbol parameter && CanCloseOver(parameter, element));
        }

        private ITypeSymbol Substitute(ITypeSymbol type, ITypeParameterSymbol parameter, ITypeSymbol argument)
        {
            return Substitute(type, item => SymbolEqualityComparer.Default.Equals(item, parameter) ? argument : item);
        }

        private ITypeSymbol Substitute(ITypeSymbol type, Func<ITypeParameterSymbol, ITypeSymbol> resolve)
        {
            if (type is ITypeParameterSymbol parameter)
            {
                return resolve(parameter);
            }

            if (type is IArrayTypeSymbol array)
            {
                return _compilation.CreateArrayTypeSymbol(Substitute(array.ElementType, resolve), array.Rank);
            }

            if (!(type is INamedTypeSymbol named) || named.TypeArguments.IsEmpty)
            {
                return type;
            }

            ITypeSymbol[] arguments = named.TypeArguments
                .Select(item => Substitute(item, resolve))
                .ToArray();

            return named.ConstructedFrom.Construct(arguments);
        }
    }
}