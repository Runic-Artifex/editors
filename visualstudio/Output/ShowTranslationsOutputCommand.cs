using System.Threading;
using System.Threading.Tasks;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.Output;

/// <summary>
/// Tools → Runic Artifex → Show Translations Output: the "Runic Artifex Translations" Output pane, with the language server's standard
/// error, start failures and, when Tools → Options → Runic Artifex DevKit → Trace is on, its messages.
/// </summary>
internal sealed class ShowTranslationsOutputCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.ShowTranslationsOutput;

    public override async Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
        => await RaxOutput.ShowAsync(await RaxOutput.TranslationsAsync(cancellationToken), cancellationToken);
}
