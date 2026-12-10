using System;
using System.IO;
using System.Linq;
using TUnit.Core;

namespace RunicArtifex.DevKit.VisualStudio.Core.Tests;

/// <summary>
/// The texts name the command DevKit runs (editors#95): for a 0.24 project, whose tool manifest lists the former tools,
/// the former commands (<see cref="RaxTools.FormerCore"/>, <see cref="RaxTools.FormerTranslations"/>); for a 0.25
/// project, and where no project is known, <c>dotnet rax dev</c> and <c>rax-translations</c>. The former names are on
/// marked lines (D090.1).
/// </summary>
public class ToolWordingTests
{
    /// <summary>A 0.24 project's manifest: the former tools at the versions of editors#94's Windows checklist.</summary>
    private static readonly string FormerManifest = $$"""{ "version": 1, "isRoot": true, "tools": { "{{RaxTools.FormerCore.Id}}": { "version": "0.24.0", "commands": [ "{{RaxTools.FormerCore.Command}}" ] }, "{{RaxTools.FormerTranslations.Id}}": { "version": "0.16.0", "commands": [ "{{RaxTools.FormerTranslations.Command}}" ] } } }""";
    private const string CurrentManifest = """{ "version": 1, "isRoot": true, "tools": { "RunicArtifex.Tool": { "version": "0.25.0", "commands": [ "rax" ] }, "RunicArtifex.Translations.Tool": { "version": "0.17.0", "commands": [ "rax-translations" ] } } }""";

    /// <summary>A solution with a 0.24 project (<c>Former/App.csproj</c>) and a 0.25 one (<c>Current/App.csproj</c>).</summary>
    private static TempDirectory Solution(out string former, out string current)
    {
        var root = new TempDirectory();
        root.Write("Former/.config/dotnet-tools.json", FormerManifest);
        root.Write("Former/App.csproj", "<Project />");
        root.Write("Former/translations/rax.json", "{}");
        root.Write("Current/.config/dotnet-tools.json", CurrentManifest);
        root.Write("Current/App.csproj", "<Project />");
        root.Write("Current/translations/rax.json", "{}");
        former = root.Full("Former/App.csproj");
        current = root.Full("Current/App.csproj");
        return root;
    }

    private static string Fixture(string name)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            string candidate = Path.Combine(directory.FullName, "visualstudio", "Core.Tests", "Fixtures", name);
            if (File.Exists(candidate)) return File.ReadAllText(candidate);
        }
        throw new InvalidOperationException(name + " not found");
    }

    private sealed class Alive : IDevSessionSource
    {
        public string? Read(string path) => null;
        public DevProcessInfo? FindProcess(int processId) => new(null);
    }

    private static string Throws(Action action)
    {
        try { action(); }
        catch (InvalidOperationException error) { return error.Message; }
        throw new InvalidOperationException("Expected an InvalidOperationException.");
    }

    [Test]
    public void The_verb_and_the_Translations_command_are_the_projects_and_rax_where_none_is_known()
    {
        using var root = Solution(out string former, out string current);
        Check.Equal("runic", RaxTools.VerbFor(former));  // rax-rename: keep
        Check.Equal("rax", RaxTools.VerbFor(current));
        Check.Equal("runic", RaxTools.VerbFor(new[] { former }));  // rax-rename: keep
        Check.Equal("rax", RaxTools.VerbFor(new[] { former, current }), "both families: the current one");
        Check.Equal("rax", RaxTools.VerbFor(Array.Empty<string>()), "no project");
        Check.Equal("runic-translations", RaxTools.TranslationsCommandFor(Path.GetDirectoryName(former)));  // rax-rename: keep
        Check.Equal("runic-translations", RaxTools.TranslationsCommandFor(root.Full("Former/translations")));  // rax-rename: keep
        Check.Equal("rax-translations", RaxTools.TranslationsCommandFor(Path.GetDirectoryName(current)));
        Check.Equal("rax-translations", RaxTools.TranslationsCommandFor(new[] { Path.GetDirectoryName(former), Path.GetDirectoryName(current) }));
        Check.Equal("rax-translations", RaxTools.TranslationsCommandFor((string?)null));
        root.Write("None/.config/dotnet-tools.json", """{ "isRoot": true, "tools": {} }""");
        Check.Equal("rax-translations", RaxTools.TranslationsCommandFor(root.Full("None")), "a manifest without the tool");
    }

    [Test]
    public void The_F5_questions_name_the_dev_that_DevKit_starts()
    {
        using var root = Solution(out string former, out string current);
        string start = DevGuard.Question(former, DevGuardDecision.AskToStart, startedHere: false);
        Check.True(start.StartsWith("dotnet runic dev --no-window does not run for App.csproj.", StringComparison.Ordinal), start);  // rax-rename: keep
        Check.True(start.Contains("Yes: start dotnet runic dev --no-window, wait until it is ready") && !start.Contains("dotnet rax"), start);  // rax-rename: keep
        Check.True(DevGuard.Question(former, DevGuardDecision.AskToRestart, startedHere: true).StartsWith("dotnet runic dev runs App.csproj's Window itself.", StringComparison.Ordinal), "restart");  // rax-rename: keep
        Check.True(DevGuard.Question(former, DevGuardDecision.AskToRestart, startedHere: false).StartsWith("dotnet runic dev runs App.csproj's Window itself and was started outside Visual Studio.", StringComparison.Ordinal), "outside");  // rax-rename: keep
        Check.True(DevGuard.Question(current, DevGuardDecision.AskToStart, startedHere: false).StartsWith("dotnet rax dev --no-window does not run", StringComparison.Ordinal), "0.25");
        Check.True(DevGuard.CheckFailed("x", RaxTools.VerbFor(former)).StartsWith("The F5 check for dotnet runic dev failed: x", StringComparison.Ordinal), "check failed");  // rax-rename: keep
        Check.True(DevGuard.CheckFailed("x").Contains("Start dotnet rax dev --no-window from Tools > Runic Artifex"), "no project known");
    }

    [Test]
    public void The_Dev_Session_section_and_its_messages_name_the_projects_dev()
    {
        using var root = Solution(out string former, out string current);
        Check.Equal("dotnet runic dev: not started", DevSessionRows.Details(former, DevSnapshot.None)[0].Label);  // rax-rename: keep
        Check.Equal("dotnet rax dev: not started", DevSessionRows.Details(current, DevSnapshot.None)[0].Label);
        var noWindow = DevSessions.Snapshot(Fixture("dev-session-no-window.json"), new Alive())!;
        var rows = DevSessionRows.Details(former, noWindow);
        Check.Equal("dotnet runic dev: ready (Window in the IDE)", rows[0].Label);  // rax-rename: keep
        Check.Equal("dotnet runic dev --no-window: start debugging the project (F5) to start the Window.", rows.Single(row => row.Label == "Window: started by the IDE").Tooltip);  // rax-rename: keep
        Check.True(DevSessionRows.Welcome(RaxTools.VerbFor(new[] { former })).StartsWith("dotnet runic dev serves the frontend", StringComparison.Ordinal), "welcome");  // rax-rename: keep
        Check.True(DevSessionRows.Welcome(RaxTools.VerbFor(Array.Empty<string>())).StartsWith("dotnet rax dev serves the frontend", StringComparison.Ordinal), "welcome without a project");

        string verb = RaxTools.VerbFor(former);
        Check.Equal("dotnet runic dev exited with code 3 before its session was ready. Its full output is in the Runic Artifex SDK Output pane.", DevExits.Message(new DevExit(3, Array.Empty<string>(), 0, verb), true));  // rax-rename: keep
        Check.Equal("dotnet runic dev stopped before its session was ready; see the Runic Artifex SDK Output pane.", DevExits.StoppedElsewhere(verb));  // rax-rename: keep
        // The service's own exit line in either family is not repeated.
        Check.True(!DevExits.Message(new DevExit(1, new[] { "build failed", "dotnet runic dev exited with code 1 (App.csproj)." }, 0, verb), false).Contains("(App.csproj)"), "own line");  // rax-rename: keep
        Check.True(DevStartGate.Waiting("App.csproj", 7, verb).StartsWith("Waiting for dotnet runic dev (process 7)", StringComparison.Ordinal), "waiting");  // rax-rename: keep
        // The way out names the menu command, whose title is the same for every project.
        string still = DevStartGate.StillStopping("App.csproj", 7, verb);
        Check.True(still.StartsWith("dotnet runic dev (process 7) for App.csproj", StringComparison.Ordinal) && still.Contains("Choose Stop dotnet rax dev to end it by force"), still);  // rax-rename: keep
        Check.True(DevStartGate.AlreadyRunning("App.csproj", 7, "starting", verb).StartsWith("dotnet runic dev (process 7) that Visual Studio started", StringComparison.Ordinal), "already running");  // rax-rename: keep
        Check.Equal("dotnet runic dev (process 7) already runs for App.csproj (ready); nothing to start.", DevStartGate.AlreadyActive("App.csproj", 7, "ready", verb));  // rax-rename: keep
        Check.True(DevStartGate.EndedLeftovers(1, verb).Contains("that dotnet runic dev left running"), "leftovers");  // rax-rename: keep
    }

    [Test]
    public void The_SDK_sections_and_doctor_name_the_projects_tool()
    {
        using var root = Solution(out string former, out string current);
        var state = new SdkProjectState(former) { DoctorRunning = true };
        Check.Equal("Running dotnet runic doctor…", SdkSections.Doctor(new[] { state }).Single().Label);  // rax-rename: keep
        state.DoctorRunning = false; state.DoctorError = "x";
        var notRun = new SdkProjectState(current);
        Check.Equal("Run dotnet rax doctor", SdkSections.Doctor(new[] { notRun, state })[0].Children.Single().Tooltip);
        Check.True(SdkSections.ViewModelsWelcome(RaxTools.VerbFor(former)).Contains("or start dotnet runic dev, to list"), "ViewModels");  // rax-rename: keep
        Check.True(SdkSections.DoctorWelcome(RaxTools.VerbFor(former)).StartsWith("dotnet runic doctor checks", StringComparison.Ordinal), "Doctor");  // rax-rename: keep
        Check.True(SdkSections.NoWindowProject(new[] { former }).StartsWith("This solution has no Window project that dotnet runic dev can run; App.csproj", StringComparison.Ordinal), "no Window project");  // rax-rename: keep
        var library = DevSessionRows.Build(new[] { new SdkProjectState(former, isWindow: false) }, _ => DevSnapshot.None).Single();
        Check.True(library.Tooltip!.StartsWith("dotnet runic dev runs a Window project", StringComparison.Ordinal), library.Tooltip);  // rax-rename: keep
        Check.Equal("dotnet runic doctor did not write a JSON envelope: not json", Throws(() => Doctor.Parse("not json", RaxTools.VerbFor(former))));  // rax-rename: keep
        Check.Equal("dotnet rax doctor returned no report.", Throws(() => Doctor.Parse("{}")));
        Check.True(HostEnvironment.Of(new System.Collections.Generic.Dictionary<string, string>()).NotDevelopmentMessage("App.csproj", "http://127.0.0.1:1/", null, RaxTools.VerbFor(former)).Contains("uses dotnet runic dev's development server"), "Window debug");  // rax-rename: keep
    }

    [Test]
    public void The_Translations_commands_name_the_tool_that_runs()
    {
        using var root = Solution(out string former, out string current);
        var launch = TranslationsTool.Find(root.Full("Former/translations"), "dotnet", null, TranslationsTool.XliffExportArguments("rax.json", "out"));
        Check.Equal("runic-translations", launch.Command);  // rax-rename: keep
        Check.Same(new[] { "tool", "run", "runic-translations", "--", "xliff", "export" }, launch.Arguments.Take(6));  // rax-rename: keep
        Check.Equal("rax-translations", TranslationsTool.Find(root.Full("Current/translations"), "dotnet", null, Array.Empty<string>()).Command);
        Check.Equal("dry run: 1 updated Nothing was written; run runic-translations xliff import or the Translations Editor to apply it.", TranslationsTool.XliffDryRunMessage("dry run: 1 updated\n", launch.Command));  // rax-rename: keep
        Check.Equal("runic-translations xliff export failed (exit code 1). See the Runic Artifex Translations output.",  // rax-rename: keep
            TranslationsTool.FailureMessage(TranslationsTool.XliffExportArguments("rax.json", "out"), new TranslationsToolResult(1, "", ""), launch.Command));

        Check.Equal("runic-translations status returned no status report.", Throws(() => TranslationStatus.Parse("Unhandled exception.", launch.Command)));  // rax-rename: keep
        var report = TranslationStatus.Parse(Fixture("translations-status.json"), launch.Command);
        Check.True(TranslationStatus.Markdown(report).Contains("From runic-translations status, the same report"), "the report");  // rax-rename: keep
        Check.True(TranslationStatus.Markdown(TranslationStatus.Parse(Fixture("translations-status.json"))).Contains("From rax-translations status"), "default");
        var project = new TranslationsProjectState(root.Full("Former/translations/rax.json")) { Loaded = true };
        Check.Equal("Status unavailable until the catalog compiles and the runic-translations tool is restored", TranslationStatus.Rows(new[] { project }, root.Path).Single().Label);  // rax-rename: keep
        Check.Equal("No translation status yet. Restore the project's runic-translations tool (dotnet tool restore).", TranslationStatus.Welcome(RaxTools.TranslationsCommandFor(new[] { root.Full("Former/translations") })));  // rax-rename: keep
    }

    [Test]
    public void The_language_servers_start_failures_and_trust_question_name_the_tool_of_the_manifest()
    {
        const string restore = "Run \"dotnet tool restore\" to make the command available.";
        string former = ServerStartFailure.Message(new ServerStartAttempt { Command = RaxTools.FormerTranslations.Command, Directory = "C:\\app", Stderr = new[] { restore } });
        Check.True(former.Contains("The local runic-translations tool is not restored. Run dotnet tool restore in C:\\app"), former);  // rax-rename: keep
        Check.True(ServerStartFailure.Message(new ServerStartAttempt { Stderr = new[] { restore } }).Contains("The local rax-translations tool is not restored."), "no manifest known");
        Check.True(ServerStartFailure.Message(new ServerStartAttempt { Command = RaxTools.FormerTranslations.Command, Stderr = new[] { "unknown command 'lsp'." } }).Contains("The restored runic-translations tool has no language server"), "wrong version");  // rax-rename: keep
        Check.True(ServerTrust.Question("C:\\app", null, null, RaxTools.FormerTranslations.Command).Contains("DevKit starts the server with dotnet tool run runic-translations, and"), "trust");  // rax-rename: keep
        Check.True(ServerTrust.Question("C:\\app", null).Contains("dotnet tool run rax-translations, and"), "trust default");
    }
}
