using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.DevSession;

/// <summary>
/// Start dotnet rax dev --no-window (VS Code: <c>rax.dev.startNoWindow</c>): the frontend only; F5 starts the
/// Window with the session file's environment (owner <c>ide</c>).
/// </summary>
internal sealed class StartDevNoWindowCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.StartDevNoWindow;

    public override void BeforeQueryStatus(OleMenuCommand command)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        command.Visible = true;
        command.Enabled = DevSessionService.Instance.CommandState().CanStart;
    }

    public override Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
        => StartDevCommand.StartAsync(package, noWindow: true, cancellationToken);
}
