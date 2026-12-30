namespace Fluentify.Semantics.Shortcut
{
    using System.Collections.Immutable;
    using System.Linq;
    using System.Threading;
    using Fluentify.Model;
    using Fluentify.Syntax;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using Microsoft.CodeAnalysis.Operations;
    using static Fluentify.Semantics.Shortcut.ValueBinder_Resources;

    /// <summary>
    /// Binds a shortcut value to a C# expression and records whether a member was inferred from the property type.
    /// </summary>
    internal sealed class ValueBinder
    {
        private readonly CancellationToken _cancellationToken;
        private readonly Compilation _compilation;

        internal ValueBinder(Compilation compilation, CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;
            _compilation = compilation;
        }

        internal bool TryBind(
            Declaration declaration,
            IPropertySymbol property,
            Property model,
            out (string Expression, bool IsNamedValue) value,
            out string error)
        {
            (string Expression, bool IsNamedValue)? binding = declaration.OmitsValue
                ? BindTypedDefault(declaration, property, model)
                : BindExplicitValue(declaration, property.Type);

            value = binding.GetValueOrDefault();
            error = default;

            if (binding.HasValue)
            {
                return true;
            }

            error = declaration.OmitsValue ? NullablePropertyRequired : string.Format(InvalidValue, property.Type.ToDisplayString());

            return false;
        }

        private static (string Expression, bool IsNamedValue)? BindTypedDefault(Declaration declaration, IPropertySymbol property, Property model)
        {
            if (declaration.SpecifiesConfigure || !property.CanAssignNull(model))
            {
                return default;
            }

            return ($"default({model.Kind.Type.Name})", false);
        }

        private static ITypeSymbol GetDeclaringType(ITypeSymbol destination)
        {
            bool isNullable = destination.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

            return isNullable && destination is INamedTypeSymbol nullable
                ? nullable.TypeArguments[0]
                : destination;
        }

        private static ISymbol GetReferencedMember(INameOfOperation operation, ITypeSymbol declaringType)
        {
            if (!(operation.Argument is IMemberReferenceOperation reference))
            {
                return default;
            }

            bool declaredOnPropertyType = SymbolEqualityComparer.Default.Equals(declaringType, reference.Member.ContainingType);

            return declaredOnPropertyType ? reference.Member : default;
        }

        private static bool IsNamedStaticMember(ISymbol member)
        {
            return member.IsStatic && member.CanBeReferencedByName;
        }

        private (string Expression, bool IsNamedValue)? BindExplicitValue(Declaration declaration, ITypeSymbol destination)
        {
            ImmutableArray<TypedConstant> arguments = declaration.Attribute.ConstructorArguments;

            if (arguments.Length == 3 && arguments[1].Value is INamedTypeSymbol provider && arguments[2].Value is string name)
            {
                ISymbol member = provider
                    .GetMembers(name)
                    .FirstOrDefault(IsNamedStaticMember);

                return BindMember(member, destination, isNamedValue: false);
            }

            if (arguments.Length != 2)
            {
                return default;
            }

            TypedConstant argument = arguments[1];
            bool isConstant = argument.Kind == TypedConstantKind.Primitive || argument.Kind == TypedConstantKind.Enum;

            if (!isConstant || argument.Type is null || argument.Value is null)
            {
                return default;
            }

            if (!IsAccessible(argument.Type))
            {
                return default;
            }

            return BindValue(declaration, argument.Type, argument.Value, destination);
        }

        private (string Expression, bool IsNamedValue)? BindConstant(ExpressionSyntax syntax, ITypeSymbol source, object value, ITypeSymbol destination)
        {
            if (!CanAssignConstant(syntax, source, destination) || !(ConstantExpression.Format(value) is string literal))
            {
                return default;
            }

            return ($"({source.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})({literal})", false);
        }

        private (string Expression, bool IsNamedValue)? BindMember(ISymbol member, ITypeSymbol destination, bool isNamedValue)
        {
            if (!(member?.ContainingType is INamedTypeSymbol type))
            {
                return default;
            }

            bool canReference = IsNamedStaticMember(member)
                && !type.IsUnboundGenericType
                && IsAccessible(type);

            if (!canReference)
            {
                return default;
            }

            ITypeSymbol source = GetMemberType(member);

            if (source is null || !_compilation.ClassifyConversion(source, destination).IsImplicit)
            {
                return default;
            }

            return (FormatMemberExpression(type, member.Name, source, destination), isNamedValue);
        }

        private (string Expression, bool IsNamedValue)? BindValue(Declaration declaration, ITypeSymbol source, object value, ITypeSymbol destination)
        {
            ExpressionSyntax syntax = GetValueSyntax(declaration.Attribute);

            if (value is string memberName && declaration.HasNamedValueMarker)
            {
                ISymbol member = GetDeclaringType(destination)
                    .GetMembers(memberName)
                    .FirstOrDefault();

                return BindMember(member, destination, isNamedValue: true);
            }

            if (value is string && GetNameOfOperation(syntax) is INameOfOperation operation)
            {
                ISymbol member = GetReferencedMember(operation, GetDeclaringType(destination));

                return BindMember(member, destination, isNamedValue: true);
            }

            return BindConstant(syntax, source, value, destination);
        }

        private bool CanAssignConstant(ExpressionSyntax constant, ITypeSymbol source, ITypeSymbol destination)
        {
            bool hasImplicitTypeConversion = _compilation.ClassifyConversion(source, destination).IsImplicit;

            if (hasImplicitTypeConversion || constant == default)
            {
                return hasImplicitTypeConversion;
            }

            return _compilation
                .GetSemanticModel(constant.SyntaxTree)
                .ClassifyConversion(constant, destination)
                .IsImplicit;
        }

        private string FormatMemberExpression(INamedTypeSymbol type, string name, ITypeSymbol source, ITypeSymbol destination)
        {
            string identifier = SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : $"@{name}";

            bool nullableSource = source.IsReferenceType
                && source.NullableAnnotation == NullableAnnotation.Annotated
                && destination.IsReferenceType
                && destination.NullableAnnotation != NullableAnnotation.Annotated
                && _compilation is CSharpCompilation csharp
                && csharp.LanguageVersion >= LanguageVersion.CSharp8;

            string suffix = nullableSource ? "!" : string.Empty;

            return $"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{identifier}{suffix}";
        }

        private ITypeSymbol GetMemberType(ISymbol member)
        {
            if (member is IFieldSymbol field && IsAccessible(field))
            {
                return field.Type;
            }

            if (!(member is IPropertySymbol property) || !(property.GetMethod is IMethodSymbol getter))
            {
                return default;
            }

            bool readable = !getter.IsAbstract && !getter.IsVirtual && IsAccessible(getter);

            return readable ? property.Type : default;
        }

        private INameOfOperation GetNameOfOperation(ExpressionSyntax syntax)
        {
            if (!(syntax is InvocationExpressionSyntax))
            {
                return default;
            }

            return _compilation
                .GetSemanticModel(syntax.SyntaxTree)
                .GetOperation(syntax, _cancellationToken) as INameOfOperation;
        }

        private ExpressionSyntax GetValueSyntax(AttributeData attribute)
        {
            SyntaxReference reference = attribute.ApplicationSyntaxReference;

            if (reference is null || !_compilation.ContainsSyntaxTree(reference.SyntaxTree))
            {
                return default;
            }

            var syntax = reference.GetSyntax(_cancellationToken) as AttributeSyntax;
            SeparatedSyntaxList<AttributeArgumentSyntax> arguments = syntax?.ArgumentList?.Arguments ?? default;

            if (arguments.Count < 2)
            {
                return default;
            }

            ExpressionSyntax value = arguments[0].NameColon?.Name.Identifier.ValueText == "value"
                ? arguments[0].Expression
                : arguments[1].Expression;

            while (value is ParenthesizedExpressionSyntax parenthesized)
            {
                value = parenthesized.Expression;
            }

            return value;
        }

        private bool IsAccessible(ISymbol symbol)
        {
            return _compilation.IsSymbolAccessibleWithin(symbol, _compilation.Assembly);
        }
    }
}