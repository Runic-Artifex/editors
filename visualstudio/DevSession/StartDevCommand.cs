using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;
using RunicArtifex.DevKit.VisualStudio.ToolWindow;

namespace RunicArtifex.DevKit.VisualStudio.DevSession;

/// <summary>
/// Start dotnet rax dev (Tools → Runic Artifex, the tool window's toolbar; VS Code: <c>rax.dev.start</c>): the development
/// server and the Window, as a child process whose output goes to the "Runic Artifex SDK" Output pane and whose diagnostics go to
/// the Error List.
/// </summary>
internal sealed class StartDevCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.StartDev;

    public override void BeforeQueryStatus(OleMenuCommand command)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        command.Visible = true;
        command.Enabled = DevSessionService.Instance.CommandState().CanStart;
    }

    public override Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
        => StartAsync(package, noWindow: false, cancellationToken);

    /// <summary>Shared with <see cref="StartDevNoWindowCommand"/>.</summary>
    internal static async Task StartAsync(RaxPackage package, bool noWindow, CancellationToken cancellationToken)
    {
        var service = DevSessionService.Instance;
        string project = await service.PickAsync(null, cancellationToken);
        await service.StartAsync(project, noWindow, ConfirmAsync, cancellationToken);
        await package.ShowToolWindowAsync(typeof(RaxToolWindow), 0, create: true, cancellationToken);
    }

    internal static async Task<bool> ConfirmAsync(string message)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        return VsShellUtilities.ShowMessageBox(ServiceProvider.GlobalProvider, message, RaxPackage.Title, OLEMSGICON.OLEMSGICON_WARNING,
            OLEMSGBUTTON.OLEMSGBUTTON_OKCANCEL, OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST) == (int)Microsoft.VisualStudio.VSConstants.MessageBoxResult.IDOK;
    }
}
