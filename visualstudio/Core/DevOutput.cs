using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RunicArtifex.DevKit.VisualStudio.Core;

/// <summary>
/// <c>dotnet rax dev</c>'s output as VS Code's <c>$rax-dev</c> and <c>$rax-dev-no-window</c> problem matchers read
/// it (<c>vscode/package.json</c> <c>problemPatterns</c>, <c>problemMatchers</c>): MSBuild-form lines become Error List
/// entries, and a new build cycle (<c>[dev] Evaluating</c>, and with the Window <c>[dev] Window exited</c> and
/// <c>[dev] Reloading</c>) replaces the previous cycle's entries, as a background matcher does.
/// </summary>
public static class DevOutput
{
    /// <summary>The <c>$rax-dev</c> pattern (sdk <c>tools/RunicArtifex.Tool/README.md</c>, "Diagnostics").</summary>
    public static readonly Regex Diagnostic = new(
        @"^\s*(?:\d+>)?(?<file>\S.*?)(?:\((?<line>\d+)(?:,(?<column>\d+))?(?:,\d+,\d+)?\))?\s*:\s+(?:\S+\s+)?(?<severity>error|warning)\s+(?<code>[A-Za-z]+\d+)\s*:\s*(?<message>.*?)(?:\s+\[[^\]]+\])?$",
        RegexOptions.CultureInvariant);

    private static readonly Regex BeginsWithWindow = new(@"^\[dev\] (Evaluating|Window exited|Reloading)", RegexOptions.CultureInvariant);
    private static readonly Regex BeginsNoWindow = new(@"^\[dev\] Evaluating", RegexOptions.CultureInvariant);
    private static readonly Regex Ends = new(@"^\[dev\] Ready$", RegexOptions.CultureInvariant);
    // dev's frontend lines of either name family (D079.13, VS Code's dev-problems.ts): the Vite plugin's tag and the code of
    // a frontend error have a former spelling through 0.24 and a renamed one from 0.25. The rename of 0.25 keeps the former
    // ones here (rename plan P11).
    private const string FormerViteTag = "runic";  // rax-rename: keep
    private const string ViteTag = "rax";
    private static readonly Regex FrontendCleared = new($@"^\[vite\] \[(?:{FormerViteTag}|{ViteTag})\] Frontend errors cleared$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The code of a frontend (Vite) error that <c>dev</c> prints as an MSBuild-form line after its <c>[vite] </c> label
    /// (SDK 0.23, sdk#1212): <c>[vite] /…/Frontend/src/App.tsx(29,50): error RAXVITE008: [vite:oxc] …</c>, the
    /// former code; <see cref="FrontendErrorCode"/> is the renamed one.
    /// </summary>
    public const string FormerFrontendErrorCode = "RUNICP008";  // rax-rename: keep
    /// <summary>The code of a frontend (Vite) error from 0.25; <see cref="FormerFrontendErrorCode"/> is the former one.</summary>
    public const string FrontendErrorCode = "RAXVITE008";
    // CSI sequences (colours, cursor) and OSC sequences (hyperlinks, titles), ended by BEL or ST.
    private static readonly Regex Escape = new(@"\x1B\[[0-9;?]*[ -/]*[@-~]|\x1B\][^\x07\x1B]*(?:\x07|\x1B\\)", RegexOptions.CultureInvariant);
    /// <summary>
    /// The label <c>dev</c> puts before each line of a process it runs (<c>[host] </c>, <c>[app] </c>, <c>[vite] </c>;
    /// sdk <c>RunningProcess</c>). Without it, a build line's file would read <c>[host] C:\…\App.cs</c>.
    /// </summary>
    private static readonly Regex ProcessLabel = new(@"^\[[A-Za-z][\w-]*\] ", RegexOptions.CultureInvariant);

    /// <summary>
    /// The arguments of <c>dotnet rax dev</c> for a project, as VS Code's task runs it. <paramref name="debugEndpoint"/>
    /// adds <c>--debug-endpoint</c> (0.22) to a <c>dev</c> with its Window, so a CS-WebUI Window opens its DevTools
    /// Protocol port because an IDE asked (D070.17); <c>--no-window</c> needs nothing. <paramref name="verb"/> is the
    /// project's core tool (<c>rax</c> or <c>rax</c>; default: by its tool manifest, <see cref="RaxTools.VerbFor"/>).
    /// </summary>
    public static IReadOnlyList<string> Arguments(string project, bool noWindow, bool debugEndpoint = false, string? verb = null)
    {
        verb ??= RaxTools.VerbFor(project);
        return noWindow ? new[] { verb, "dev", "--no-window", "--project", project }
            : debugEndpoint ? new[] { verb, "dev", "--debug-endpoint", "--project", project } : new[] { verb, "dev", "--project", project };
    }

    /// <summary>The line without terminal colour codes.</summary>
    public static string Plain(string line) => Escape.Replace(line, "");

    /// <summary>
    /// The Error List entry of one output line, or null. A relative file resolves against <paramref name="directory"/>
    /// (<c>dev</c>'s working directory, the project's), as the matcher's <c>autoDetect</c> does. Runic Artifex codes link to their
    /// entry in the diagnostics catalog at the project's tool version.
    /// </summary>
    public static RaxErrorEntry? Parse(string line, string directory, string? toolVersion = null)
    {
        var match = Diagnostic.Match(ProcessLabel.Replace(Plain(line), "", 1));
        if (!match.Success) return null;
        string file = match.Groups["file"].Value.Trim();
        try { if (!Path.IsPathRooted(file)) file = Path.GetFullPath(Path.Combine(directory, file)); }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException) { }
        int lineNumber = match.Groups["line"].Success ? int.Parse(match.Groups["line"].Value) : 1;
        int column = match.Groups["column"].Success ? int.Parse(match.Groups["column"].Value) : 1;
        string code = match.Groups["code"].Value;
        return new RaxErrorEntry(
            match.Groups["severity"].Value == "error" ? RaxErrorSeverity.Error : RaxErrorSeverity.Warning, code,
            $"{code}: {match.Groups["message"].Value}", file, Math.Max(0, lineNumber - 1), Math.Max(0, column - 1),
            RaxHelpLinks.IsRaxCode(code) ? RaxHelpLinks.Diagnostic(code, toolVersion) : "");
    }

    /// <summary>Whether the line starts a new build cycle of the matcher for this mode.</summary>
    public static bool BeginsCycle(string line, bool noWindow) => (noWindow ? BeginsNoWindow : BeginsWithWindow).IsMatch(Plain(line));

    /// <summary><c>[dev] Ready</c>.</summary>
    public static bool IsReady(string line) => Ends.IsMatch(Plain(line).TrimEnd());

    /// <summary>
    /// <c>[vite] [rax] Frontend errors cleared</c>, or its 0.25 spelling: each module that failed compiles again, so the
    /// frontend error rows (<see cref="IsFrontendError"/>) go (SDK 0.23).
    /// </summary>
    public static bool IsFrontendErrorsCleared(string line) => FrontendCleared.IsMatch(Plain(line).TrimEnd());

    /// <summary>Whether the entry is a frontend (Vite) error, which only <see cref="IsFrontendErrorsCleared"/> or a new cycle removes.</summary>
    public static bool IsFrontendError(RaxErrorEntry entry)
        => string.Equals(entry.Code, FrontendErrorCode, StringComparison.OrdinalIgnoreCase)
        || string.Equals(entry.Code, FormerFrontendErrorCode, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// The Error List entries of one running <c>dotnet rax dev</c>: <see cref="Add"/> each output line (standard output
/// and error); it returns true when the entries changed. Not thread-safe; the caller serializes lines.
/// <para>
/// <c>[dev] Ready</c> also drops the build errors read before it: <c>dev</c> is ready only after a build that succeeded,
/// so they belong to a build that the fix replaced (after a failed build <c>dotnet watch</c> waits for a change, rebuilds
/// and starts the Window again without a new <c>Window exited</c>). Warnings stay until the next cycle. Frontend errors
/// (<see cref="DevOutput.FrontendErrorCode"/>, after the <c>[vite] </c> label) stay until
/// <c>[vite] [rax] Frontend errors cleared</c> or the next cycle (editors#52).
/// </para>
/// </summary>
public sealed class DevProblems
{
    private readonly string directory;
    private readonly bool noWindow;
    private readonly string? toolVersion;
    private readonly List<RaxErrorEntry> entries = new();
    private readonly HashSet<string> seen = new(StringComparer.Ordinal);

    public DevProblems(string project, bool noWindow, string? toolVersion = null)
    {
        directory = Path.GetDirectoryName(project) ?? "";
        this.noWindow = noWindow; this.toolVersion = toolVersion;
    }

    public IReadOnlyList<RaxErrorEntry> Entries => entries.ToList();

    public bool Add(string line)
    {
        if (DevOutput.BeginsCycle(line, noWindow))
        {
            if (entries.Count == 0) return false;
            entries.Clear(); seen.Clear();
            return true;
        }
        // A .NET build that succeeded fixes the build errors, not the frontend's.
        if (DevOutput.IsReady(line)) return Remove(entry => entry.Severity == RaxErrorSeverity.Error && !DevOutput.IsFrontendError(entry));
        if (DevOutput.IsFrontendErrorsCleared(line)) return Remove(DevOutput.IsFrontendError);
        if (DevOutput.Parse(line, directory, toolVersion) is not { } entry) return false;
        // MSBuild repeats a build's diagnostics in its summary; one entry each.
        if (!seen.Add(Key(entry))) return false;
        entries.Add(entry);
        return true;
    }

    private bool Remove(Predicate<RaxErrorEntry> match)
    {
        if (entries.RemoveAll(match) == 0) return false;
        seen.Clear();
        foreach (var kept in entries) seen.Add(Key(kept));
        return true;
    }

        private static string Key(RaxErrorEntry entry) => $"{entry.Severity}|{entry.File}|{entry.Line}|{entry.Column}|{entry.Text}";
}

/// <summary>What the pre-F5 guard does when F5 (or Ctrl+F5) starts a Runic Artifex startup project (D070.6).</summary>
public enum DevGuardDecision
{
    /// <summary><c>dev --no-window</c> is ready with owner <c>ide</c>: launch.</summary>
    Launch,
    /// <summary><c>dev --no-window</c> is starting: launch, its frontend follows (VS Code waits; the IDE cannot block a build that long).</summary>
    LaunchWhileStarting,
    /// <summary>No <c>dev</c> runs: ask whether to start <c>dev --no-window</c> or continue without it.</summary>
    AskToStart,
    /// <summary><c>dev</c> runs its own Window: ask whether to restart it with <c>--no-window</c> or continue without.</summary>
    AskToRestart,
}

/// <summary>
/// The pre-F5 guard (PARITY §2.2, D070.6): Visual Studio has no <c>preLaunchTask</c>, so when F5 or Ctrl+F5 starts a
/// Runic Artifex startup project and no <c>dotnet rax dev --no-window</c> (owner <c>ide</c>) runs, the extension asks first.
/// VS Code's <c>rax</c> debug type starts <c>dev --no-window</c> without asking and remembers nothing, so the guard
/// asks each time (no per-solution choice).
/// </summary>
public static class DevGuard
{
    /// <summary>The command set of Debug.Start and Debug.StartWithoutDebugging (Visual Studio's guidVSStd97).</summary>
    public static readonly Guid LaunchCommandSet = new("5efc7975-14bc-11cf-9b2b-00aa00573819");
    /// <summary>Debug.Start (F5; cmdidStart). In break mode the same command continues.</summary>
    public const uint StartCommand = 295;
    /// <summary>Debug.StartWithoutDebugging (Ctrl+F5; cmdidStartNoDebug).</summary>
    public const uint StartWithoutDebuggingCommand = 368;

    /// <summary>
    /// Which launch a command is: true for Debug.Start, false for Debug.StartWithoutDebugging, null for any other
    /// command, which the guard passes on.
    /// </summary>
    public static bool? LaunchKind(Guid commandSet, uint command)
    {
        if (commandSet != LaunchCommandSet) return null;
        return command switch
        {
            StartCommand => true,
            StartWithoutDebuggingCommand => false,
            _ => null,
        };
    }

    /// <summary>
    /// The project the guard asks about when a launch command runs: the first startup project (in the solution's
    /// startup order) that is a Window project, as <paramref name="sdkProjects"/> (<see cref="SdkSections.DevTargets"/>)
    /// spells it (the dev session's key). Null while the debugger is not in design mode (F5 then continues a running
    /// session) and when no startup project is a Window project: a library or test project is no dev target.
    /// </summary>
    public static string? Target(IReadOnlyList<string> startupProjects, IReadOnlyList<string> sdkProjects, bool debuggerInDesignMode)
    {
        if (!debuggerInDesignMode) return null;
        foreach (string startup in startupProjects)
            if (sdkProjects.FirstOrDefault(project => string.Equals(project, startup, StringComparison.OrdinalIgnoreCase)) is { } match) return match;
        return null;
    }

    /// <summary>
    /// The guard could not decide (an error while reading the startup project or the dev session): it says so instead
    /// of skipping the question. OK continues without <c>dev</c>, Cancel cancels the launch. <paramref name="verb"/> is the
    /// project's core tool when the check found the project (<see cref="RaxTools.VerbFor(string)"/>), else <c>rax</c>.
    /// </summary>
    public static string CheckFailed(string reason, string? verb = null)
    {
        string dev = $"dotnet {verb ?? RaxTools.DefaultCore.Verb} dev";
        return $"The F5 check for {dev} failed: {reason}\n\n"
            + $"OK: start without {dev} --no-window (the Window then shows the production frontend).\n"
            + $"Cancel: do not start. Start {dev} --no-window from Tools > Runic Artifex, then press F5 again.";
    }

    public static DevGuardDecision Decide(DevSnapshot snapshot)
    {
        if (snapshot.IsActive && snapshot.Session?.Window?.OwnedByIde == true)
            return snapshot.State == DevState.Ready ? DevGuardDecision.Launch : DevGuardDecision.LaunchWhileStarting;
        return snapshot.IsActive ? DevGuardDecision.AskToRestart : DevGuardDecision.AskToStart;
    }

    /// <summary>
    /// The question; Yes starts (or restarts with) <c>--no-window</c>, No continues without, Cancel cancels the launch.
    /// It names the <c>dev</c> DevKit runs: <paramref name="verb"/>, by default the project's core tool (<see cref="RaxTools.VerbFor(string)"/>; editors#95).
    /// </summary>
    public static string Question(string project, DevGuardDecision decision, bool startedHere, string? verb = null)
    {
        string name = Path.GetFileName(project);
        string dev = $"dotnet {verb ?? RaxTools.VerbFor(project)} dev";
        return decision switch
        {
            DevGuardDecision.AskToStart =>
                $"{dev} --no-window does not run for {name}. It serves the frontend that the Window you are starting loads in Development.\n\n"
                + $"Yes: start {dev} --no-window, wait until it is ready, then start the Window.\n"
                + "No: continue without it.\nCancel: do not start.",
            DevGuardDecision.AskToRestart when startedHere =>
                $"{dev} runs {name}'s Window itself. Restart it with --no-window so that Visual Studio starts the Window?\n\n"
                + "Yes: restart it with --no-window, wait until it is ready, then start the Window.\n"
                + "No: continue without it (two Windows may run).\nCancel: do not start.",
            DevGuardDecision.AskToRestart =>
                $"{dev} runs {name}'s Window itself and was started outside Visual Studio. Stop it with Ctrl+C in its terminal and start the Window again to use --no-window.\n\n"
                + "Yes or No: continue anyway (two Windows may run).\nCancel: do not start.",
            _ => "",
        };
    }
}

/// <summary>Which Window project a dev command without a target acts on.</summary>
public static class DevTargets
{
    public const string Ambiguous = "This solution has several Window projects. Open a file of the one to use, or make it the startup project.";

    /// <summary>
    /// Of the Window projects (<see cref="SdkSections.DevTargets"/>; a library or test project is never one), the only
    /// one; with several, the one containing the active document, else the startup project when it is one (Visual
    /// Studio has no quick pick; VS Code asks). Throws <see cref="InvalidOperationException"/> when none fits, naming
    /// <paramref name="libraries"/> when the solution has only those (<see cref="SdkSections.NoWindowProject"/>).
    /// </summary>
    public static string Pick(IReadOnlyList<string> projects, string? activeDocument, IReadOnlyList<string>? startupProjects, IReadOnlyList<string>? libraries = null)
    {
        if (projects.Count == 0) throw new InvalidOperationException(SdkSections.NoWindowProject(libraries ?? Array.Empty<string>()));
        if (projects.Count == 1) return projects[0];
        if (!string.IsNullOrEmpty(activeDocument))
        {
            var containing = projects.Where(project => IsUnder(activeDocument!, Path.GetDirectoryName(project) ?? "")).ToList();
            if (containing.Count == 1) return containing[0];
            // Nested projects: the deepest directory wins.
            if (containing.Count > 1) return containing.OrderByDescending(project => project.Length).First();
        }
        var startup = projects.Where(project => startupProjects?.Contains(project, StringComparer.OrdinalIgnoreCase) == true).ToList();
        if (startup.Count == 1) return startup[0];
        throw new InvalidOperationException(Ambiguous);
    }

    private static bool IsUnder(string file, string directory)
    {
        if (directory.Length == 0) return false;
        string prefix = directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        try { return Path.GetFullPath(file).StartsWith(Path.GetFullPath(prefix), StringComparison.OrdinalIgnoreCase); }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException) { return false; }
    }
}
