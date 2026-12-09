using System;
using System.ComponentModel.Design;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using RunicArtifex.DevKit.VisualStudio.Core;
using RunicArtifex.DevKit.VisualStudio.ToolWindow;

namespace RunicArtifex.DevKit.VisualStudio.Commands;

/// <summary>
/// Registers one <see cref="OleMenuCommand"/> per entry of <see cref="RaxCommandCatalog"/> with its handler. A Runic Artifex
/// SDK command (<see cref="RaxCommand.SdkOnly"/>) stays hidden, whatever its handler says, until
/// <see cref="RaxSdkState"/> has found a Runic Artifex SDK project (<see cref="RaxActivation.ShowsSdkFeatures"/>).
/// </summary>
internal static class CommandRegistrar
{
    private static bool sdkShown;

    public static async Task RegisterAsync(RaxPackage package, CancellationToken cancellationToken)
    {
        var handlers = typeof(RaxCommandHandler).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(RaxCommandHandler).IsAssignableFrom(type))
            .Select(type => (RaxCommandHandler)Activator.CreateInstance(type))
            .ToList();
        foreach (var command in RaxCommandCatalog.All)
        {
            int count = handlers.Count(handler => handler.Id == command.Id);
            if (count != 1) throw new InvalidOperationException($"Command {command.Symbol} has {count} handlers; it needs exactly one.");
        }
        if (handlers.FirstOrDefault(handler => RaxCommandCatalog.All.All(command => command.Id != handler.Id)) is { } unknown)
            throw new InvalidOperationException($"{unknown.GetType().Name} handles 0x{unknown.Id:X4}, which is not in the command table.");

        await package.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var menu = await package.GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService
            ?? throw new InvalidOperationException("Visual Studio command service is unavailable.");
        var commandSet = new Guid(RaxCommandIds.CommandSet);
        foreach (var handler in handlers)
        {
            var command = new OleMenuCommand((_, _) => Execute(package, handler), new CommandID(commandSet, handler.Id));
            command.BeforeQueryStatus += (sender, _) =>
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                var target = (OleMenuCommand)sender;
                handler.BeforeQueryStatus(target);
                var state = RaxSdkState.Instance;
                if (!RaxCommandCatalog.IsVisible(handler.Id, state.Scanned, state.Projects.Count)) target.Visible = target.Enabled = false;
            };
            menu.AddCommand(command);
        }
        RaxSdkState.Instance.Changed += (_, _) => _ = package.JoinableTaskFactory.RunAsync(() => UpdateWhenSdkShownChangesAsync(package));
        await UpdateWhenSdkShownChangesAsync(package);
    }

    /// <summary>The toolbar queries its commands' status only when told to; tell it when the SDK commands appear or go.</summary>
    private static async Task UpdateWhenSdkShownChangesAsync(RaxPackage package)
    {
        var state = RaxSdkState.Instance;
        bool shown = RaxActivation.ShowsSdkFeatures(state.Scanned, state.Projects.Count);
        await package.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (shown == sdkShown) return;
        sdkShown = shown;
        if (await package.GetServiceAsync(typeof(SVsUIShell)) is IVsUIShell shell) shell.UpdateCommandUI(0);
    }

    private static void Execute(RaxPackage package, RaxCommandHandler handler)
    {
        _ = package.JoinableTaskFactory.RunAsync(async () =>
        {
            try { await handler.ExecuteAsync(package, package.DisposalToken); }
            catch (OperationCanceledException) { }
            catch (Debugging.HungAttachEndedException error) { SdkOutput.WriteLine(error.Message); }
            catch (DevExitException error)
            {
                SdkOutput.WriteLine($"{RaxPackage.Title}: {error.Message}");
                await DevSession.ToolRestore.ReportAsync(package, error.Project, error.Exit, package.DisposalToken);
            }
            catch (Exception error)
            {
                SdkOutput.WriteLine($"{RaxPackage.Title}: {error.GetType().Name}: {error.Message}");
                await package.JoinableTaskFactory.SwitchToMainThreadAsync();
                VsClosing.ShowMessage(package, error.Message, OLEMSGICON.OLEMSGICON_CRITICAL);
            }
        });
    }
}
