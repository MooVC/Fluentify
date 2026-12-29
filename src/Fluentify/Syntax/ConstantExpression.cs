namespace Fluentify.Syntax
{
    using Microsoft.CodeAnalysis.CSharp;

    internal static class ConstantExpression
    {
        internal static string Format(object value)
        {
            switch (value)
            {
                case string text:
                    return SymbolDisplay.FormatLiteral(text, quote: true);
                case char character:
                    return SymbolDisplay.FormatLiteral(character, quote: true);
                case float number when float.IsNaN(number):
                    return "float.NaN";
                case float number when float.IsPositiveInfinity(number):
                    return "float.PositiveInfinity";
                case float number when float.IsNegativeInfinity(number):
                    return "float.NegativeInfinity";
                case double number when double.IsNaN(number):
                    return "double.NaN";
                case double number when double.IsPositiveInfinity(number):
                    return "double.PositiveInfinity";
                case double number when double.IsNegativeInfinity(number):
                    return "double.NegativeInfinity";
                case float number:
                    return SyntaxFactory.Literal(number).Text;
                case double number:
                    return SyntaxFactory.Literal(number).Text;
                case decimal number:
                    return SyntaxFactory.Literal(number).Text;
                default:
                    return SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false);
            }
        }
    }
}