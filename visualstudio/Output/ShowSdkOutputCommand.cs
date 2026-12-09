using System.Threading;
using System.Threading.Tasks;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.Output;

/// <summary>Tools → Runic Artifex → Show Runic Artifex SDK Output, also on the Runic Artifex tool window's toolbar: the "Runic Artifex SDK" Output pane.</summary>
internal sealed class ShowSdkOutputCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.ShowSdkOutput;

    public override async Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
        => await RaxOutput.ShowAsync(await RaxOutput.SdkAsync(cancellationToken), cancellationToken);
}
