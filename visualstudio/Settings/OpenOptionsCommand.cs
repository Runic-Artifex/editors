using System.Threading;
using System.Threading.Tasks;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.Settings;

/// <summary>Tools → Runic Artifex → Options...: opens Tools → Options → Runic Artifex DevKit (<see cref="RaxOptionsPage"/>).</summary>
internal sealed class OpenOptionsCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.OpenOptions;

    public override async Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        package.ShowOptionPage(typeof(RaxOptionsPage));
    }
}
