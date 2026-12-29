namespace Fluentify.Semantics;

using Microsoft.CodeAnalysis;

internal static partial class DefinitionExtensions
{
    public static IParameterSymbol GetParameter(this Definition definition, string name)
    {
        return definition
            .GetProperty(name)
            .GetParameter();
    }
}