namespace Fluentify.FluentifyCodeFixProviderTests;

using System.Composition.Hosting;
using Fluentify.CodeFixes;
using Microsoft.CodeAnalysis.CodeFixes;

public sealed class WhenTheProviderIsDiscovered
{
    [Test]
    public void GivenTheCodeFixAssemblyThenTheWorkspaceCanComposeTheSharedProvider()
    {
        // Arrange
        using CompositionHost host = new ContainerConfiguration()
            .WithAssembly(typeof(FluentifyCodeFixProvider).Assembly)
            .CreateContainer();

        // Act
        CodeFixProvider provider = host.GetExport<CodeFixProvider>();

        // Assert
        _ = provider.ShouldBeOfType<FluentifyCodeFixProvider>();
        host
            .GetExport<CodeFixProvider>()
            .ShouldBeSameAs(provider);
    }
}