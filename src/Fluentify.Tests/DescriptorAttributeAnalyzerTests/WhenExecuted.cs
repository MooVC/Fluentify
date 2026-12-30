namespace Fluentify.DescriptorAttributeAnalyzerTests;

using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

public abstract partial class WhenExecuted
    : AnalyzerTests<DescriptorAttributeAnalyzer, DescriptorAttributeGenerator>
{
    private static readonly Type[] _generators =
    [
        typeof(AutoInitializeWithAttributeGenerator),
        typeof(DescriptorAttributeGenerator),
        typeof(FluentifyAttributeGenerator),
        typeof(IgnoreAttributeGenerator),
        typeof(ShortcutAttributeGenerator),
        typeof(SkipAutoInitializationAttributeGenerator),
    ];

    protected WhenExecuted(ReferenceAssemblies assemblies, LanguageVersion languageVersion)
        : base(assemblies, languageVersion, _generators)
    {
    }

    protected static DiagnosticResult GetExpectedCollectionConflict(string member, string name)
    {
        return GetExpectedInvalidCollectionDescriptorRule(member, $"Choose a distinct name. '{name}' conflicts with another member or generated method");
    }

    protected static DiagnosticResult GetExpectedInvalidCollectionDescriptorRule(string member, string reason)
    {
        return new DiagnosticResult(DescriptorAttributeAnalyzer.InvalidCollectionDescriptorRule)
            .WithArguments(member, reason)
            .WithLocation(0);
    }

    protected static DiagnosticResult GetExpectedDisregardedRule(string member, LinePosition position)
    {
        return GetExpected(position, DescriptorAttributeAnalyzer.DisregardedRule, member);
    }

    protected static DiagnosticResult GetExpectedDuplicateDescriptorRule(
        string descriptor,
        string member,
        string duplicate,
        string @class,
        LinePosition position)
    {
        return GetExpected(position, DescriptorAttributeAnalyzer.DuplicateDescriptorRule, descriptor, member, duplicate, @class);
    }

    protected static DiagnosticResult GetExpectedMissingFluentifyRule(string member, string @class, LinePosition position)
    {
        return GetExpected(position, DescriptorAttributeAnalyzer.MissingFluentifyRule, member, @class);
    }

    protected static DiagnosticResult GetExpectedRedundantRule(string descriptor, string member, LinePosition position)
    {
        return GetExpected(position, DescriptorAttributeAnalyzer.RedundantRule, descriptor, member);
    }

    protected static DiagnosticResult GetExpectedValidNamingRule(string descriptor, LinePosition position)
    {
        return GetExpected(position, DescriptorAttributeAnalyzer.ValidNamingRule, descriptor);
    }

    private static DiagnosticResult GetExpected(LinePosition position, DiagnosticDescriptor rule, params object[] arguments)
    {
        return new DiagnosticResult(rule)
            .WithArguments(arguments)
            .WithLocation(position);
    }
}