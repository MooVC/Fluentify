namespace Fluentify.CodeFixes;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;

internal static class CodeFixSafety
{
    internal static async Task<bool> IsSafeAsync(Solution original, CodeAction action, CancellationToken cancellationToken)
    {
        ImmutableArray<CodeActionOperation> operations = await action
            .GetOperationsAsync(cancellationToken)
            .ConfigureAwait(false);
        Solution? updated = operations
            .OfType<ApplyChangesOperation>()
            .SingleOrDefault()
            ?.ChangedSolution;

        if (updated == default)
        {
            return false;
        }

        foreach (ProjectId id in GetAffectedProjects(original, updated))
        {
            bool safe = await IsSafeAsync(original.GetProject(id)!, updated.GetProject(id)!, cancellationToken)
                .ConfigureAwait(false);

            if (!safe)
            {
                return false;
            }
        }

        return true;
    }

    private static IEnumerable<ProjectId> GetAffectedProjects(Solution original, Solution updated)
    {
        ProjectDependencyGraph graph = original.GetProjectDependencyGraph();

        return updated
            .GetChanges(original)
            .GetProjectChanges()
            .SelectMany(change => graph
                .GetProjectsThatTransitivelyDependOnThisProject(change.ProjectId)
                .Prepend(change.ProjectId))
            .Distinct()
            .Where(id => original.GetProject(id)?.SupportsCompilation == true);
    }

    private static Dictionary<(string Id, string? Path, string Message), int> CountErrors(Compilation compilation, CancellationToken cancellationToken)
    {
        return compilation
            .GetDiagnostics(cancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .GroupBy(diagnostic => (diagnostic.Id, diagnostic.Location.SourceTree?.FilePath, diagnostic.GetMessage()))
            .ToDictionary(group => group.Key, group => group.Count());
    }

    private static bool IntroducesErrors(Compilation original, Compilation updated, CancellationToken cancellationToken)
    {
        Dictionary<(string Id, string? Path, string Message), int> errors = CountErrors(updated, cancellationToken);

        if (errors.Count == 0)
        {
            return false;
        }

        Dictionary<(string Id, string? Path, string Message), int> existing = CountErrors(original, cancellationToken);

        return errors.Any(error => !existing.TryGetValue(error.Key, out int count) || error.Value > count);
    }

    private static async Task<bool> IsSafeAsync(Project original, Project updated, CancellationToken cancellationToken)
    {
        Compilation? before = await original
            .GetCompilationAsync(cancellationToken)
            .ConfigureAwait(false);
        Compilation? after = await updated
            .GetCompilationAsync(cancellationToken)
            .ConfigureAwait(false);

        if (before == default || after == default || IntroducesErrors(before, after, cancellationToken))
        {
            return false;
        }

        foreach (Document document in original.Documents)
        {
            bool preserved = await MethodBindings
                .ArePreservedAsync(document, updated.GetDocument(document.Id)!, cancellationToken)
                .ConfigureAwait(false);

            if (!preserved)
            {
                return false;
            }
        }

        return true;
    }
}