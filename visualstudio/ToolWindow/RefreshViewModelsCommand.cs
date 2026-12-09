using System.Threading;
using System.Threading.Tasks;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.ToolWindow;

/// <summary>
/// Refresh ViewModels (the tool window's toolbar): finds the solution's Runic Artifex SDK projects again and reloads each one's
/// newest development source map into the ViewModels section (VS Code: <c>rax.viewModels.refresh</c>).
/// </summary>
internal sealed class RefreshViewModelsCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.RefreshViewModels;

    public override Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
        => RaxSdkState.Instance.RescanAsync(cancellationToken);
}
