namespace Fluentify.FluentifyCodeFixProviderTests;

using System.Reflection;
using Fluentify.CodeFixes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

internal sealed class CodeFixTest<TAnalyzer>
    : CSharpCodeFixTest<TAnalyzer, FluentifyCodeFixProvider, DefaultVerifier>
    where TAnalyzer : DiagnosticAnalyzer, new()
{
    internal CodeFixTest()
    {
        ReferenceAssemblies = ReferenceAssemblies.Net.Net80;
        TestBehaviors = TestBehaviors.SkipGeneratedSourcesCheck;

        Assembly assembly = typeof(FluentifyAttributeGenerator).Assembly;
        IAnalyzerAssemblyLoader loader = Substitute.For<IAnalyzerAssemblyLoader>();
        _ = loader
            .LoadFromPath(assembly.Location)
            .Returns(assembly);

        var generators = new AnalyzerFileReference(assembly.Location, loader);
        SolutionTransforms.Add((solution, project) => solution.AddAnalyzerReference(project, generators));
    }

    protected override ParseOptions CreateParseOptions()
    {
        return new CSharpParseOptions(LanguageVersion.CSharp12);
    }
}