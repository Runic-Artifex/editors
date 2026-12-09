using System;
using System.Collections.Generic;
using System.Linq;

namespace RunicArtifex.DevKit.VisualStudio.Core;

/// <summary>
/// The command IDs of <c>Commands.vsct</c> (command set <see cref="CommandSet"/>). VS-1 lays out the whole table so
/// later slices only add handler files; <c>CommandTableTests</c> keeps this class, the <c>.vsct</c> and the handlers in step.
/// </summary>
public static class RaxCommandIds
{
    /// <summary>guidRaxCommands. New with the DevKit identity (0.22).</summary>
    public const string CommandSet = "95a991f7-e4e2-4ce5-ad24-454213efa92f";

    // Translations. 0x0100 and 0x0101 were the two commands of Runic MF2 Translations, which kept their DTE names until
    // 0.24 (D070.5); since 0.25 every command's canonical name is RunicArtifex.<symbol> (D101.5).
    public const int PreviewMessage = 0x0100;
    public const int RestartLanguageServer = 0x0101;
    public const int ShowTranslationsOutput = 0x0102;
    public const int ExportXliff = 0x0103;
    public const int ImportXliffDryRun = 0x0104;
    public const int ImportCatalog = 0x0105;
    public const int OverrideLibraryMessage = 0x0106;
    public const int ShowTranslationStatus = 0x0107;
    public const int RefreshTranslationStatus = 0x0108;

    // Runic Artifex SDK: dotnet rax dev.
    public const int StartDev = 0x0200;
    public const int StartDevNoWindow = 0x0201;
    public const int StopDev = 0x0202;
    public const int OpenDevServer = 0x0203;
    public const int OpenSessionFile = 0x0204;
    public const int ShowSdkOutput = 0x0205;

    // Runic Artifex SDK: doctor and ViewModels.
    public const int RunDoctor = 0x0210;
    public const int RefreshViewModels = 0x0220;

    // Runic Artifex SDK: debugging.
    public const int DebugWindow = 0x0230;
    public const int AttachToPage = 0x0231;

    // The Runic Artifex tool window and settings.
    public const int ShowToolWindow = 0x0300;
    public const int OpenOptions = 0x0301;

    /// <summary>The Runic Artifex tool window's toolbar (a ToolWindowToolbar menu in the same command set).</summary>
    public const int ToolWindowToolbar = 0x1000;
}

/// <summary>The PARITY §7.2 slice that implements a command; until it lands, the command is a hidden stub.</summary>
public enum RaxSlice
{
    /// <summary>Works in this build.</summary>
    Implemented,
    /// <summary>Options page, Output panes, start-failure InfoBar, UIContext activation.</summary>
    Vs2,
    /// <summary>Dev session follower, start/stop dev, open server and session file.</summary>
    Vs3,
    /// <summary>Dev Session section and toolbar state (VS-4b); the ViewModels and Doctor sections (VS-4a) are implemented.</summary>
    Vs4,
    /// <summary>Debug the Window, attach to the page.</summary>
    Vs5,
    /// <summary>XLIFF, catalog import, library overrides, translation status.</summary>
    Vs6,
}

/// <summary>One command of the table: its <c>.vsct</c> symbol, title and owner.</summary>
public sealed class RaxCommand
{
    internal RaxCommand(int id, string symbol, string title, RaxSlice slice, string? canonicalName = null, bool sdkOnly = false)
    {
        Id = id; Symbol = symbol; Title = title; Slice = slice; CanonicalName = canonicalName; SdkOnly = sdkOnly;
    }

    public int Id { get; }
    /// <summary>The IDSymbol name in <c>Commands.vsct</c>, equal to the <see cref="RaxCommandIds"/> constant.</summary>
    public string Symbol { get; }
    /// <summary>The menu text.</summary>
    public string Title { get; }
    public RaxSlice Slice { get; }
    /// <summary>A fixed DTE command name, for the commands that already had one.</summary>
    public string? CanonicalName { get; }
    /// <summary>
    /// A Runic Artifex SDK command: visible only by <see cref="RaxActivation.ShowsSdkFeatures"/>, and DefaultInvisible in
    /// <c>Commands.vsct</c> so that it stays hidden before the package loads.
    /// </summary>
    public bool SdkOnly { get; }
}

public static class RaxCommandCatalog
{
    public static IReadOnlyList<RaxCommand> All { get; } = new[]
    {
        new RaxCommand(RaxCommandIds.PreviewMessage, nameof(RaxCommandIds.PreviewMessage), "Preview Message", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.RestartLanguageServer, nameof(RaxCommandIds.RestartLanguageServer), "Restart Language Server", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.ShowTranslationsOutput, nameof(RaxCommandIds.ShowTranslationsOutput), "Show Translations Output", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.ExportXliff, nameof(RaxCommandIds.ExportXliff), "Export XLIFF...", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.ImportXliffDryRun, nameof(RaxCommandIds.ImportXliffDryRun), "Import XLIFF (Dry Run)...", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.ImportCatalog, nameof(RaxCommandIds.ImportCatalog), "Import .resx or i18next Catalog...", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.OverrideLibraryMessage, nameof(RaxCommandIds.OverrideLibraryMessage), "Override Library Message...", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.ShowTranslationStatus, nameof(RaxCommandIds.ShowTranslationStatus), "Show Translation Status", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.RefreshTranslationStatus, nameof(RaxCommandIds.RefreshTranslationStatus), "Refresh Translation Status", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.StartDev, nameof(RaxCommandIds.StartDev), "Start dotnet rax dev", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.StartDevNoWindow, nameof(RaxCommandIds.StartDevNoWindow), "Start dotnet rax dev --no-window", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.StopDev, nameof(RaxCommandIds.StopDev), "Stop dotnet rax dev", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.OpenDevServer, nameof(RaxCommandIds.OpenDevServer), "Open the Development Server", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.OpenSessionFile, nameof(RaxCommandIds.OpenSessionFile), "Open the dev Session File", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.ShowSdkOutput, nameof(RaxCommandIds.ShowSdkOutput), "Show SDK Output", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.RunDoctor, nameof(RaxCommandIds.RunDoctor), "Run dotnet rax doctor", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.RefreshViewModels, nameof(RaxCommandIds.RefreshViewModels), "Refresh ViewModels", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.DebugWindow, nameof(RaxCommandIds.DebugWindow), "Debug the Window", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.AttachToPage, nameof(RaxCommandIds.AttachToPage), "Attach to the Page (JavaScript)", RaxSlice.Implemented, sdkOnly: true),
        new RaxCommand(RaxCommandIds.ShowToolWindow, nameof(RaxCommandIds.ShowToolWindow), "Runic Artifex", RaxSlice.Implemented),
        new RaxCommand(RaxCommandIds.OpenOptions, nameof(RaxCommandIds.OpenOptions), "Options...", RaxSlice.Implemented),
    };

    public static RaxCommand Get(int id) => All.FirstOrDefault(command => command.Id == id)
        ?? throw new ArgumentOutOfRangeException(nameof(id), $"0x{id:X4} is not a Runic Artifex command.");

    /// <summary>Whether the command shows: Translations and general commands always, Runic Artifex SDK commands by <see cref="RaxActivation.ShowsSdkFeatures"/>.</summary>
    public static bool IsVisible(int id, bool scanned, int sdkProjects) => !Get(id).SdkOnly || RaxActivation.ShowsSdkFeatures(scanned, sdkProjects);

    /// <summary>What a stub says when it runs before its slice lands. Stubs normally stay hidden.</summary>
    public static string NotAvailableYet(int id) => $"{Get(id).Title} is not available yet in this build of DevKit.";
}
