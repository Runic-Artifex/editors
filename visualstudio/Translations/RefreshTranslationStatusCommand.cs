using System.Threading;
using System.Threading.Tasks;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.Translations;

/// <summary>
/// Refresh Translation Status (the Runic Artifex tool window's toolbar and the Translations section): finds the solution's
/// rax.json projects again and reads each one's <c>rax-translations status</c> (VS Code: <c>rax.translations.refreshStatusView</c>).
/// </summary>
internal sealed class RefreshTranslationStatusCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.RefreshTranslationStatus;

    public override Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
        => TranslationStatusState.Instance.RefreshAsync(cancellationToken);
}
