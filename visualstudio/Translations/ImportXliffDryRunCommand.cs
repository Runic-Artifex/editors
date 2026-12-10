using System.IO;
using System.Threading;
using System.Threading.Tasks;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.Translations;

/// <summary>
/// Tools → Runic Artifex → Import XLIFF (Dry Run)…: <c>rax-translations xliff import --dry-run</c> of an XLIFF 2.1 file the user
/// picks. It reports each unit's outcome in the Runic Artifex Translations Output pane and writes nothing, as VS Code's
/// <c>rax.translations.importXliffDryRun</c>.
/// </summary>
internal sealed class ImportXliffDryRunCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.ImportXliffDryRun;

    public override async Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
    {
        string? project = await TranslationsWorkspace.ChooseProjectAsync(cancellationToken);
        if (project == null) return;
        await package.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        string? source = FilePickers.File("Check import", Path.GetDirectoryName(project), "XLIFF 2.1 (*.xliff;*.xlf)|*.xliff;*.xlf");
        if (source == null) return;
        var run = await TranslationsWorkspace.RunToolResultAsync(project, TranslationsTool.XliffImportDryRunArguments(project, source), cancellationToken);
        await TranslationsWorkspace.ShowOutputAsync(cancellationToken);
        await TranslationsWorkspace.InformAsync(TranslationsTool.XliffDryRunMessage(run.Stdout, run.Command), cancellationToken);
    }
}
