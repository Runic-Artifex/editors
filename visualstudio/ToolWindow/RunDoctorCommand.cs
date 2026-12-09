using System.Threading;
using System.Threading.Tasks;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.ToolWindow;

/// <summary>
/// Run dotnet rax doctor (Tools → Runic Artifex, the tool window's toolbar, the Error List's context menu): shows the Runic Artifex tool
/// window and runs <c>dotnet rax doctor --format json --fail-on never</c> for the Runic Artifex SDK project of the active
/// document, or for every one, into the Doctor section and the Error List (VS Code: <c>rax.doctor.run</c>).
/// </summary>
internal sealed class RunDoctorCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.RunDoctor;

    public override async Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
    {
        await package.ShowToolWindowAsync(typeof(RaxToolWindow), 0, create: true, cancellationToken);
        await RaxSdkState.Instance.RunDoctorAsync(null, cancellationToken);
    }
}
