using System.Threading;
using System.Threading.Tasks;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.Output;

/// <summary>Tools → Runic → Show Runic SDK Output, also on the Runic tool window's toolbar: the "Runic SDK" Output pane.</summary>
internal sealed class ShowSdkOutputCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.ShowSdkOutput;

    public override async Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
        => await RaxOutput.ShowAsync(await RaxOutput.SdkAsync(cancellationToken), cancellationToken);
}
