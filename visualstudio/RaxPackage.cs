using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;
using RunicArtifex.DevKit.VisualStudio.Migration;
using RunicArtifex.DevKit.VisualStudio.Settings;
using RunicArtifex.DevKit.VisualStudio.ToolWindow;

namespace RunicArtifex.DevKit.VisualStudio;

/// <summary>
/// The Runic Artifex DevKit package. It registers the whole command table (<c>Commands.vsct</c>, one handler per command,
/// <see cref="CommandRegistrar"/>), the Runic Artifex tool window and Tools → Options → Runic Artifex DevKit; features live in their
/// handler and section files, so later slices do not edit this class.
/// </summary>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideMenuResource("Menus.ctmenu", 1)]
// Loads in the background only for a Runic Artifex solution (Core/RaxActivation.cs): the rule context (a RaxApplication
// project, a Runic Artifex Translations build, an MF2 editor), or the workspace context that Activation/RaxWorkspaceProbe
// sets from the solution's files. The language client (MEF) still starts on the ramf2 content type by itself.
[ProvideUIContextRule(RaxActivation.RuleContext, RaxActivation.RuleName, RaxActivation.RuleExpression,
    new[] { RaxActivation.SdkProjectTerm, RaxActivation.FormerSdkProjectTerm, RaxActivation.TranslationsBuildTerm, RaxActivation.FormerTranslationsBuildTerm, RaxActivation.MessageEditorTerm },
    new[] { RaxActivation.SdkProjectValue, RaxActivation.FormerSdkProjectValue, RaxActivation.TranslationsBuildValue, RaxActivation.FormerTranslationsBuildValue, RaxActivation.MessageEditorValue })]
[ProvideAutoLoad(RaxActivation.RuleContext, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideAutoLoad(RaxActivation.WorkspaceContext, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideToolWindow(typeof(RaxToolWindow), Style = VsDockStyle.Tabbed, Window = ToolWindowGuids80.SolutionExplorer)]
[ProvideOptionPage(typeof(RaxOptionsPage), RaxSettings.OptionsCategory, RaxSettings.OptionsPage, 0, 0, true)]
// New GUIDs with the DevKit identity (0.22): the former Runic MF2 Translations package, which may still be
// installed next to this one, keeps 38646832-a96f-4fd1-b33a-108353a854da and its command set.
[Guid(PackageGuid)]
public sealed class RaxPackage : AsyncPackage
{
    public const string PackageGuid = "be2a06be-886d-4e5b-ac97-5853699532bb";
    public const string Title = "Runic Artifex DevKit";

    /// <summary>Tools → Options → Runic Artifex DevKit → General.</summary>
    internal RaxOptionsPage Options => (RaxOptionsPage)GetDialogPage(typeof(RaxOptionsPage));

    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        _ = JoinableTaskFactory.RunAsync(() => FormerExtensionNotice.ShowIfInstalledAsync(this, DisposalToken));
        // The rename (D079.13): offers rax migrate, or its guide, for a solution whose tool manifests list the former tool IDs.
        _ = JoinableTaskFactory.RunAsync(() => FormerToolNotice.ShowIfNeededAsync(this, DisposalToken));
        await CommandRegistrar.RegisterAsync(this, cancellationToken);
        // Follows the dev session files and advises the pre-F5 guard (DevSession/).
        _ = JoinableTaskFactory.RunAsync(() => DevSession.DevSessionService.Instance.InitializeAsync(this, DisposalToken));
        // "Break all processes" that a Visual Studio ended with while a Runic Artifex debugging session had it off (Debugging/).
        _ = JoinableTaskFactory.RunAsync(Debugging.BreakAllProcesses.RecoverAsync);
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        VsClosing.Advise(this);
    }

    /// <summary>
    /// Visual Studio is closing: end a page attach that is still waiting (editors#44) on the thread pool. DevKit
    /// itself never refuses the close.
    /// </summary>
    protected override int QueryClose(out bool canClose)
    {
        VsClosing.Begin(VsClosing.Reason);
        return base.QueryClose(out canClose);
    }
}
