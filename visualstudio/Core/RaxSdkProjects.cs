using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RunicArtifex.DevKit.VisualStudio.Core;

/// <summary>
/// Runic Artifex SDK projects and their <c>RunicArtifex.Tool</c> tool, as VS Code's <c>vscode/src/workspace.ts</c> finds them.
/// </summary>
public static class RaxSdkProjects
{
    // A project of either name family is a Runic Artifex SDK project through 1.0.x (D079.13, VS Code's workspace.ts): the former
    // package and property names of 0.24 and the renamed ones of 0.25. The rename of 0.25 keeps the former names here
    // (rename plan P11).
    internal const string FormerPackageFamily = "Runic";  // rax-rename: keep
    internal const string PackageFamily = "RunicArtifex";
    internal const string FormerPropertyPrefix = "Runic";  // rax-rename: keep
    internal const string PropertyPrefix = "Rax";
    // The start of a package or project name, and the prefix of a property, of either family, as regular expressions.
    private const string SdkPackage = $@"(?:{FormerPackageFamily}|{PackageFamily})\.";
    private const string SdkProperty = $"(?:{FormerPropertyPrefix}|{PropertyPrefix})";

    private static readonly Regex WindowProject = new($@"<{SdkProperty}ApplicationFrontendWindowProject>\s*true\s*<", RegexOptions.IgnoreCase);
    private static readonly Regex SdkReference = new($@"<(?:PackageReference|ProjectReference)\b[^>]*\bInclude\s*=\s*""[^""]*\b{SdkPackage}(?:Application|Desktop|Platform)\b[^""]*""", RegexOptions.IgnoreCase);
    private static readonly Regex NotWindow = new($@"<(?:{SdkProperty}ApplicationFrontendClientLibrary|IsTestProject)>\s*true\s*<", RegexOptions.IgnoreCase);
    private static readonly Regex TestReference = new($@"<(?:PackageReference|ProjectReference)\b[^>]*\bInclude\s*=\s*""[^""]*\b(?:Microsoft\.NET\.Test\.Sdk|TUnit|xunit(?:\.v3)?|NUnit|MSTest(?:\.Sdk)?|{SdkPackage}Application\.Testing)\b[^""]*""", RegexOptions.IgnoreCase);
    private static readonly Regex OutputType = new(@"<OutputType(?:\s[^>]*)?>\s*([A-Za-z]+)\s*<", RegexOptions.IgnoreCase);
    private static readonly Regex WebOrWorkerSdk = new(@"<Project\b[^>]*\bSdk\s*=\s*""Microsoft\.NET\.Sdk\.(?:Web|Worker)\b", RegexOptions.IgnoreCase);
    private static readonly Regex ToolVersionPattern = new(@"^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$");

    /// <summary>
    /// True for a project file of the Runic Artifex SDK: a Window project (<c>RaxApplicationFrontendWindowProject</c>), or one
    /// that references a <c>RunicArtifex.Application.*</c>, <c>RunicArtifex.Desktop*</c> or <c>RunicArtifex.Platform.*</c> package or project, of
    /// either name family. A project that references only Runic Artifex Translations packages is not one.
    /// </summary>
    public static bool IsSdkProject(string projectText) => WindowProject.IsMatch(projectText) || SdkReference.IsMatch(projectText);

    /// <summary>
    /// True for a Runic Artifex SDK project that <c>dotnet rax dev</c> can run, a Window project (VS Code:
    /// <c>isWindowProject</c>): one that sets <c>RaxApplicationFrontendWindowProject</c>, or an executable
    /// (<c>OutputType</c> <c>Exe</c> or <c>WinExe</c>, or the Web and Worker SDKs without an <c>OutputType</c>) that is
    /// neither a client library (<c>RaxApplicationFrontendClientLibrary</c>) nor a test project (<c>IsTestProject</c>,
    /// or a reference to a test framework or <c>RunicArtifex.Application.Testing</c>). <c>dev</c> stops on a library with
    /// RAXDEV1005, so a library is no dev target; the ViewModels and Doctor sections still list it.
    /// </summary>
    public static bool IsWindowProject(string projectText)
    {
        if (!IsSdkProject(projectText)) return false;
        if (WindowProject.IsMatch(projectText)) return true;
        if (NotWindow.IsMatch(projectText) || TestReference.IsMatch(projectText)) return false;
        var outputs = OutputType.Matches(projectText).Cast<Match>().Select(match => match.Groups[1].Value).ToList();
        if (outputs.Count > 0) return outputs.Any(output => output.Equals("Exe", StringComparison.OrdinalIgnoreCase) || output.Equals("WinExe", StringComparison.OrdinalIgnoreCase));
        return WebOrWorkerSdk.IsMatch(projectText);
    }

    /// <summary>The Window projects (<see cref="IsWindowProject"/>) among Runic Artifex SDK project files; an unreadable file is none.</summary>
    public static IReadOnlyList<string> WindowProjects(IEnumerable<string> projectFiles)
        => projectFiles.Where(file =>
        {
            try { return IsWindowProject(File.ReadAllText(file)); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
        }).ToList();

    /// <summary>The <c>.csproj</c> files among a solution's project files that are Runic Artifex SDK projects, sorted and unique.</summary>
    public static IReadOnlyList<string> Find(IEnumerable<string> projectFiles)
    {
        var result = new List<string>();
        foreach (string file in projectFiles.Where(file => !string.IsNullOrEmpty(file)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || !Path.IsPathRooted(file)) continue;
            string text;
            try { text = File.ReadAllText(file); } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; }
            if (IsSdkProject(text)) result.Add(file);
        }
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    private static readonly HashSet<string> Skipped = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "node_modules", "artifacts", "dist", "www" };

    /// <summary>
    /// The Runic Artifex SDK projects below a folder (at most <paramref name="depth"/> levels, skipping hidden, build and
    /// package directories), as VS Code's workspace detection finds them; for a folder opened without a solution.
    /// </summary>
    public static IReadOnlyList<string> Scan(string root, int depth = 4)
    {
        var files = new List<string>();
        void Visit(string directory, int level)
        {
            try { files.AddRange(Directory.GetFiles(directory, "*.csproj")); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return; }
            if (level >= depth) return;
            string[] children;
            try { children = Directory.GetDirectories(directory); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return; }
            foreach (string child in children)
            {
                string name = Path.GetFileName(child);
                if (!name.StartsWith(".", StringComparison.Ordinal) && !Skipped.Contains(name)) Visit(child, level + 1);
            }
        }
        Visit(root, 0);
        return Find(files);
    }

    /// <summary>The core tool version (<c>RunicArtifex.Tool</c> or <c>RunicArtifex.Tool</c>) a tool manifest pins, or null.</summary>
    public static string? ToolVersion(string manifestText) => RaxTools.Find(manifestText)?.Version;

    /// <summary>
    /// The core tool version of the nearest tool manifest (<c>.config/dotnet-tools.json</c> or <c>dotnet-tools.json</c>)
    /// at or above the project's directory that lists the tool, if any.
    /// </summary>
    public static string? ProjectToolVersion(string project) => RaxTools.ProjectCoreTool(project)?.Version;

    internal static string HelpRef(string? toolVersion)
        => toolVersion != null && ToolVersionPattern.IsMatch(toolVersion) ? "v" + toolVersion : "main";
}

/// <summary>Links to sdk's documentation for Runic Artifex diagnostics and doctor checks (VS Code: <c>vscode/src/diagnostics.ts</c>).</summary>
public static class RaxHelpLinks
{
    /// <summary>The former families, which a tool of 0.24 or earlier prints (D079.13, D093.5).</summary>
    private const string FormerCodeFamilies = "RUNICBRIDGE|RAPPCLI|RAPPDEV|RAPPPKG|RCLI|RUNICP";  // rax-rename: keep
    private static readonly Regex RaxCode = new(@"^(?:RAXBRIDGE|RAXTOOL|RAXDEV|RAXPKG|RAXCLI|RAXVITE|" + FormerCodeFamilies + @")\d{3,4}$");

    // D080 Q14: a release before the rename (0.24 and earlier) keeps its names at its tag: the former repository name and
    // tool README path (GitHub redirects the repository; the anchors are that release's).
    private const string FormerRepository = "Runic-Artifex/runic-sdk";  // rax-rename: keep
    private const string FormerToolReadme = "tools/dotnet-runic/README.md";  // rax-rename: keep

    /// <summary>Whether the version is a release before the rename (0.25.0): its tag has the former names.</summary>
    public static bool IsFormerRelease(string? toolVersion)
        => RaxSdkProjects.HelpRef(toolVersion) is var reference && Regex.Match(reference, @"^v0\.(\d+)\.") is { Success: true } match && int.Parse(match.Groups[1].Value) < 25;
    private static string Repository(string? toolVersion) => IsFormerRelease(toolVersion) ? FormerRepository : "Runic-Artifex/sdk";

    /// <summary>Runic Artifex diagnostic codes from <c>dotnet rax</c>, the Bridge generator, the build targets and the Vite plugin (<c>RAXVITE</c>).</summary>
    public static bool IsRaxCode(string code) => RaxCode.IsMatch(code);

    /// <summary>
    /// The code's entry in docs/diagnostics.md at the release tag of the project's <c>RunicArtifex.Tool</c> tool
    /// (<c>v&lt;version&gt;</c>), or on <c>main</c> when the version is unknown.
    /// </summary>
    public static string Diagnostic(string code, string? toolVersion = null)
        => $"https://github.com/{Repository(toolVersion)}/blob/{RaxSdkProjects.HelpRef(toolVersion)}/docs/diagnostics.md#{code.ToLowerInvariant()}";

    /// <summary>The RunicArtifex.Tool README section that lists the doctor checks.</summary>
    public static string Doctor(string? toolVersion = null)
        => $"https://github.com/{Repository(toolVersion)}/blob/{RaxSdkProjects.HelpRef(toolVersion)}/{(IsFormerRelease(toolVersion) ? FormerToolReadme : "tools/RunicArtifex.Tool/README.md")}#doctor-json-output";
}
