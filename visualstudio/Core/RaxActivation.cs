using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RunicArtifex.DevKit.VisualStudio.Core;

/// <summary>
/// When Visual Studio loads the Runic Artifex DevKit package (PARITY §5): only in a solution with a Runic Artifex project. Two UI
/// contexts load it, and the Tools → Runic Artifex menu is visible in either:
/// <list type="bullet">
/// <item><see cref="RuleContext"/>, a rule Visual Studio evaluates without loading anything of Runic Artifex: a project
/// with the <c>RaxApplication</c> capability (Runic Artifex Views, sdk#1080), a project that imports Runic Artifex
/// Translations' build props, or an active <c>.mf2</c>/<c>.ramf2</c> editor (the language client's content type).</item>
/// <item><see cref="WorkspaceContext"/>, which a small probe package sets after reading the solution's files with
/// <see cref="RaxWorkspace.Detect"/>: Runic Artifex SDK projects of SDKs without the capability, and Translations
/// workspaces without a C# project (a <c>rax.json</c>, or a tool manifest with the former Translations tool ID (0.24) or,
/// after the rename, <c>RunicArtifex.Translations.Tool</c>; <see cref="RaxTools"/>).</item>
/// </list>
/// </summary>
public static class RaxActivation
{
    /// <summary>The rule-based UI context; <see cref="RuleExpression"/> over <see cref="RuleTerms"/>.</summary>
    public const string RuleContext = "a3c1e0d8-6f43-4c5e-9b1d-2e7f4a8c9d10";
    public const string RuleName = "DevKit: Runic Artifex solution or message editor";
    public const string RuleExpression = SdkProjectTerm + " | " + FormerSdkProjectTerm + " | " + TranslationsBuildTerm + " | " + FormerTranslationsBuildTerm + " | " + MessageEditorTerm;
    public const string SdkProjectTerm = "SdkProject";
    public const string SdkProjectValue = "SolutionHasProjectCapability:" + SdkCapability;
    /// <summary>A project of SDK 0.24 (the former capability), through 1.0.x (D079.13, D093.5).</summary>
    public const string FormerSdkProjectTerm = "FormerSdkProject";
    public const string FormerSdkProjectValue = "SolutionHasProjectCapability:" + FormerSdkCapability;
    public const string TranslationsBuildTerm = "TranslationsBuild";
    /// <summary>RunicArtifex.Translations.Build.props sets this property in every project that uses the Translations build.</summary>
    public const string TranslationsBuildValue = "SolutionHasProjectBuildProperty:RaxTranslationsToolCommand=.";
    /// <summary>The Translations build props of 0.16 set the former property, through 1.0.x.</summary>
    public const string FormerTranslationsBuildTerm = "FormerTranslationsBuild";
    public const string FormerTranslationsBuildValue = "SolutionHasProjectBuildProperty:RunicTranslationsToolCommand=.";  // rax-rename: keep
    public const string MessageEditorTerm = "MessageEditor";
    public const string MessageEditorValue = "ActiveEditorContentType:" + MessageContentType;

    /// <summary>The custom UI context the probe activates for a solution <see cref="RaxWorkspace.Detect"/> recognizes.</summary>
    public const string WorkspaceContext = "5d9e2b47-1c86-4f0a-a3e5-7b2c6d8f0e41";

    /// <summary>The package that probes each opened solution (loaded with every solution; it only reads files).</summary>
    public const string ProbePackage = "c8f4a2e6-3b71-4d95-8e0c-9a1b5d7f2c63";

    public const string SdkCapability = "RaxApplication";
    public const string FormerSdkCapability = "RunicApplication";  // rax-rename: keep

    /// <summary>
    /// Whether the Runic Artifex SDK commands (Tools → Runic Artifex, the tool window's toolbar, the Error List's Run Doctor) and the
    /// Dev Session, ViewModels and Doctor sections show: once the solution's projects have been read and one of them is a
    /// Runic Artifex SDK project. Until then, and in a solution with only Runic Artifex Translations, they stay hidden, and the
    /// Translations commands and section show alone (README "Where to find it").
    /// </summary>
    public static bool ShowsSdkFeatures(bool scanned, int sdkProjects) => scanned && sdkProjects > 0;
    public const string MessageContentType = "ramf2";
}

/// <summary>
/// The Translations project file and message files of either name family through 1.0.x (D079.13, D079.26, D079.29):
/// <c>rax.json</c> and <c>.ramf2</c> (Translations 0.17), and the former project file and extension of 0.16, current
/// first. VS Code: <c>vscode/src/workspace.ts</c>.
/// </summary>
public static class RaxFiles
{
    public const string FormerProjectFile = "runic.json";  // rax-rename: keep
    public const string FormerMessageExtension = ".rmf2";  // rax-rename: keep
    public static IReadOnlyList<string> ProjectFiles { get; } = new[] { "rax.json", FormerProjectFile };
    public static IReadOnlyList<string> MessageExtensions { get; } = new[] { ".mf2", ".ramf2", FormerMessageExtension };
    public static bool IsProjectFile(string name) => ProjectFiles.Contains(name, StringComparer.OrdinalIgnoreCase);
    public static bool IsMessageFile(string path) => MessageExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
}

/// <summary>What a solution directory holds, with the rules of VS Code's <c>vscode/src/workspace.ts</c>.</summary>
public sealed class RaxWorkspace
{
    /// <summary>Directories never searched: build output, package installs (and every dot directory, such as <c>.git</c>).</summary>
    private static readonly HashSet<string> Skipped = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "node_modules", "artifacts", "dist", "www" };

    /// <summary>How deep below the solution directory projects are searched, as VS Code's <c>searchDepth</c>.</summary>
    public const int SearchDepth = 4;

    private RaxWorkspace(IReadOnlyList<string> sdkProjects, IReadOnlyList<string> translationsProjects, IReadOnlyList<string> toolManifests, IReadOnlyList<string> allToolManifests)
    {
        SdkProjects = sdkProjects; TranslationsProjects = translationsProjects; ToolManifests = toolManifests; AllToolManifests = allToolManifests;
    }

    /// <summary><c>.csproj</c> files of the Runic Artifex SDK (<see cref="IsRaxSdkProject"/>), sorted.</summary>
    public IReadOnlyList<string> SdkProjects { get; }
    /// <summary><c>rax.json</c> files, sorted.</summary>
    public IReadOnlyList<string> TranslationsProjects { get; }
    /// <summary>Tool manifests (<c>.config/dotnet-tools.json</c> or <c>dotnet-tools.json</c>) that declare a Translations tool, sorted.</summary>
    public IReadOnlyList<string> ToolManifests { get; }
    /// <summary>Every tool manifest found, sorted (the rename's migration offer reads them).</summary>
    public IReadOnlyList<string> AllToolManifests { get; }

    public bool HasSdkProject => SdkProjects.Count > 0;
    public bool IsTranslationsWorkspace => TranslationsProjects.Count > 0 || ToolManifests.Count > 0;
    /// <summary>True when the Runic Artifex DevKit package should load for this solution.</summary>
    public bool IsRax => HasSdkProject || IsTranslationsWorkspace;

    /// <summary>
    /// A project file of the Runic Artifex SDK: a Window project (<c>RaxApplicationFrontendWindowProject</c>), or one that
    /// references a <c>RunicArtifex.Application.*</c>, <c>RunicArtifex.Desktop*</c> or <c>RunicArtifex.Platform.*</c> package or project, of
    /// either name family. A project that references only Runic Artifex Translations packages is not one.
    /// </summary>
    public static bool IsRaxSdkProject(string projectText) => RaxSdkProjects.IsSdkProject(projectText);

    /// <summary>
    /// A tool manifest that declares the Translations tool: <c>RunicArtifex.Translations.Tool</c> or, after the rename,
    /// <c>RunicArtifex.Translations.Tool</c> (any case).
    /// </summary>
    public static bool IsTranslationsToolManifest(string manifestText)
        => Regex.IsMatch(manifestText, @"""(?:dotnet-runic-translations|RunicArtifex\.Translations\.Tool)""\s*:", RegexOptions.IgnoreCase);  // rax-rename: keep

    /// <summary>Reads the solution directory and its subdirectories, at most <paramref name="depth"/> levels down.</summary>
    public static RaxWorkspace Detect(string root, int depth = SearchDepth)
    {
        var sdk = new List<string>();
        var translations = new List<string>();
        var manifests = new List<string>();
        var allManifests = new List<string>();
        void Visit(string directory, int level)
        {
            foreach (string manifest in RaxTools.ManifestsIn(directory))
            {
                allManifests.Add(manifest);
                if (IsTranslationsToolManifest(Read(manifest))) manifests.Add(manifest);
            }
            IEnumerable<string> files, directories;
            try { files = Directory.EnumerateFiles(directory).ToList(); directories = Directory.EnumerateDirectories(directory).ToList(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return; }
            foreach (string file in files)
            {
                string name = Path.GetFileName(file);
                if (name.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)) { if (IsRaxSdkProject(Read(file))) sdk.Add(file); }
                else if (RaxFiles.IsProjectFile(name)) translations.Add(file);
            }
            if (level >= depth) return;
            foreach (string child in directories)
            {
                string name = Path.GetFileName(child);
                if (!name.StartsWith(".", StringComparison.Ordinal) && !Skipped.Contains(name)) Visit(child, level + 1);
            }
        }
        if (Directory.Exists(root)) Visit(root, 0);
        return new RaxWorkspace(Sorted(sdk), Sorted(translations), Sorted(manifests), Sorted(allManifests));
    }

    private static IReadOnlyList<string> Sorted(List<string> paths) => paths.OrderBy(path => path, StringComparer.Ordinal).ToList();

    private static string Read(string file)
    {
        // An unreadable file is not a Runic Artifex one.
        try { return File.ReadAllText(file); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return ""; }
    }
}
