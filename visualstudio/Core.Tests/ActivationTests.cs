using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TUnit.Core;

namespace RunicArtifex.DevKit.VisualStudio.Core.Tests;

/// <summary>When the package loads: the rule context, the probe's file rules (VS Code's workspace.ts) and their wiring.</summary>
public class ActivationTests
{
    // The former tool IDs and command come from RaxTools, whose lines the rename keeps (rename plan P11).
    private static readonly string FormerCore = RaxTools.FormerCore.Id;
    private static readonly string FormerTranslations = RaxTools.FormerTranslations.Id;
    private static readonly string TranslationsManifest = $$"""{ "version": 1, "isRoot": true, "tools": { "{{FormerTranslations}}": { "version": "0.13.0", "commands": [ "{{RaxTools.FormerTranslations.Command}}" ] } } }""";

    [Test]
    public void Sdk_projects_are_window_projects_or_reference_the_rax_sdk()
    {
        Check.True(RaxWorkspace.IsRaxSdkProject("<Project><PropertyGroup><RaxApplicationFrontendWindowProject> true </RaxApplicationFrontendWindowProject></PropertyGroup></Project>"), "window project");
        Check.True(RaxWorkspace.IsRaxSdkProject("""<PackageReference Include="RunicArtifex.Application.Views" Version="0.21.0" />"""), "RunicArtifex.Application.*");
        Check.True(RaxWorkspace.IsRaxSdkProject("""<packagereference Version="1" include="RunicArtifex.Desktop.WebView2" />"""), "RunicArtifex.Desktop*, any case and order");
        Check.True(RaxWorkspace.IsRaxSdkProject("""<ProjectReference Include="..\..\src\RunicArtifex.Platform.Linux\RunicArtifex.Platform.Linux.csproj" />"""), "RunicArtifex.Platform.* project");
        Check.True(!RaxWorkspace.IsRaxSdkProject("""<PackageReference Include="RunicArtifex.Translations" Version="0.13.0" />"""), "Translations only");
        Check.True(!RaxWorkspace.IsRaxSdkProject("<RaxApplicationFrontendWindowProject>false</RaxApplicationFrontendWindowProject>"), "explicitly not a window");
        Check.True(!RaxWorkspace.IsRaxSdkProject("""<PackageReference Include="NotRax.ApplicationX" />"""), "lookalike");
    }

    [Test]
    public void A_translations_tool_manifest_declares_dotnet_rax_translations()
    {
        Check.True(RaxWorkspace.IsTranslationsToolManifest(TranslationsManifest), "the repository's manifest");
        Check.True(RaxWorkspace.IsTranslationsToolManifest("""{"tools":{"runicartifex.TRANSLATIONS.Tool" :{}}}"""), "NuGet IDs are case-insensitive");
        Check.True(!RaxWorkspace.IsTranslationsToolManifest("""{ "tools": { "RunicArtifex.Tool": { "version": "0.21.0" } } }"""), "RunicArtifex.Tool only");
        Check.True(!RaxWorkspace.IsTranslationsToolManifest("""{ "tools": { "x": { "description": "not RunicArtifex.Translations.Tool" } } }"""), "a value, not a tool");
        Check.True(RaxWorkspace.IsTranslationsToolManifest("""{ "tools": { "runicartifex.translations.tool": { "version": "0.17.0", "commands": [ "rax-translations" ] } } }"""), "RunicArtifex.Translations.Tool");
        Check.True(!RaxWorkspace.IsTranslationsToolManifest("""{ "tools": { "runicartifex.tool": {} } }"""), "the core tool only");
    }

    [Test]
    public void The_core_tool_is_RunicArtifex_Tool_or_dotnet_rax_in_either_manifest_location()
    {
        Check.Equal("rax", RaxTools.Find("""{ "tools": { "runicartifex.tool": { "version": "0.25.0", "commands": [ "rax" ] } } }""")?.Tool.Verb);
        Check.Equal("runic", RaxTools.Find($$"""{ "tools": { "{{FormerCore}}": { "version": "0.24.0" } } }""")?.Tool.Verb);  // rax-rename: keep
        Check.Equal("0.25.0", RaxTools.Find($$"""{ "tools": { "{{FormerCore}}": { "version": "0.24.0" }, "RunicArtifex.Tool": { "version": "0.25.0" } } }""")?.Version, "the new ID wins mid-migration");
        Check.Equal(null, RaxTools.Find("""{ "tools": { "dotnet-ef": {} } }"""));
        Check.Equal(null, RaxTools.Find("not json"));
        Check.Equal("rax-translations", RaxTools.TranslationsCommand($$"""{ "tools": { "a": { "commands": [ "{{RaxTools.FormerTranslations.Command}}" ] }, "b": { "commands": [ "rax-translations" ] } } }"""));
        Check.Equal("runic-translations", RaxTools.TranslationsCommand(TranslationsManifest));  // rax-rename: keep

        using var root = new TempDirectory();
        root.Write("src/App/App.csproj", "<Project />");
        string project = root.Full("src/App/App.csproj");
        root.Write("dotnet-tools.json", """{ "isRoot": true, "tools": { "runicartifex.tool": { "version": "0.25.0" } } }""");
        Check.Equal("0.25.0", RaxSdkProjects.ProjectToolVersion(project), "the root dotnet-tools.json of .NET 10");
        Check.Equal(root.Full("dotnet-tools.json"), RaxTools.ProjectCoreTool(project)?.Manifest);
        root.Write(".config/dotnet-tools.json", $$"""{ "tools": { "{{FormerCore}}": { "version": "0.24.0" } } }""");
        Check.Equal("0.24.0", RaxSdkProjects.ProjectToolVersion(project), ".config/dotnet-tools.json is read first");
        root.Write("src/dotnet-tools.json", """{ "isRoot": true, "tools": {} }""");
        Check.Equal(null, RaxSdkProjects.ProjectToolVersion(project), "a nearer root manifest ends the search");
        Check.Equal(root.Full("src"), RaxTools.ManifestDirectory(root.Full("src/dotnet-tools.json")));
        Check.Equal(root.Path, RaxTools.ManifestDirectory(root.Full(".config/dotnet-tools.json")));
    }

    [Test]
    public void Former_tool_IDs_get_a_migration_offer_only_where_RunicArtifex_Tool_is_available()
    {
        using (var root = new TempDirectory())
        {
            root.Write("dotnet-tools.json", $$"""{ "tools": { "{{FormerCore}}": { "version": "0.24.0" }, "{{FormerTranslations.ToUpperInvariant()}}": { "version": "0.16.0" } } }""");
            var workspace = RaxWorkspace.Detect(root.Path);
            Check.Same(new[] { root.Full("dotnet-tools.json") }, workspace.ToolManifests);
            var manifests = MigrationOffer.SolutionManifests(workspace, root.Path);
            Check.Equal(root.Path, MigrationOffer.ProbeDirectory(manifests));
            // An old ID only, and no rax resolves (0.24, before the rename ships): no offer, not even the guide.
            Check.Equal(null, MigrationOffer.For(manifests), "old IDs only");
            // An old ID and a rax that resolves (here a global rax --version): the offer runs it.
            var offer = MigrationOffer.For(manifests, new MigrateRunner(root.Path, globalRax: true))!;
            Check.Same(new[] { "dotnet-runic", "dotnet-runic-translations" }, offer.FormerIds);  // rax-rename: keep
            Check.True(offer.Runner.GlobalRax && offer.Runner.Directory == root.Path, "the resolved global rax");
            Check.True(offer.Message.Contains("dotnet-runic → RunicArtifex.Tool (rax)"), offer.Message);  // rax-rename: keep
        }
        using (var root = new TempDirectory())
        {
            root.Write("web/.config/dotnet-tools.json", $$"""{ "tools": { "RunicArtifex.Tool": { "version": "0.25.0" }, "{{FormerTranslations}}": {} } }""");
            var manifests = MigrationOffer.SolutionManifests(RaxWorkspace.Detect(root.Path), root.Path);
            Check.Equal(null, MigrationOffer.ProbeDirectory(manifests), "listed: no probe");
            var offer = MigrationOffer.For(manifests)!;
            Check.Same(new[] { "dotnet-runic-translations" }, offer.FormerIds);  // rax-rename: keep
            Check.True(!offer.Runner.GlobalRax && offer.Runner.Directory == root.Full("web"), "dotnet rax from the manifest's folder");
        }
        using (var root = new TempDirectory())
        {
            root.Write(".config/dotnet-tools.json", """{ "tools": { "runicartifex.tool": {}, "runicartifex.translations.tool": {} } }""");
            Check.Equal(null, MigrationOffer.For(MigrationOffer.SolutionManifests(RaxWorkspace.Detect(root.Path), root.Path)), "new IDs only");
        }
        Check.Same(new[] { "rax", "migrate", "--dry-run", "--json" }, RaxTools.MigrateArguments(dryRun: true));
        Check.Same(new[] { "migrate", "--json" }, RaxTools.MigrateArguments(dryRun: false, globalRax: true));
        Check.Same(new[] { "rax", "--version" }, RaxTools.RaxVersionArguments(globalRax: false));
        Check.Equal("2 rewritten, 0 moved, 1 reported", MigrationOffer.Summary("""{ "payload": { "rewritten": [ 1, 2 ], "moved": [], "reported": [ 3 ] } }"""));
        Check.Equal("Nothing to do.", MigrationOffer.Summary("Nothing to do.\n"));
    }

    [Test]
    public void Detect_reads_the_solution_like_the_VS_Code_workspace_scan()
    {
        using var root = new TempDirectory();
        root.Write("App/App.csproj", """<Project><ItemGroup><PackageReference Include="RunicArtifex.Application.Views" /></ItemGroup></Project>""");
        root.Write("Lib/Lib.csproj", "<Project />");
        root.Write("translations/rax.json", "{}");
        root.Write("a/b/c/d/Deep.csproj", "<RaxApplicationFrontendWindowProject>true</RaxApplicationFrontendWindowProject>");
        root.Write("a/b/c/d/e/TooDeep.csproj", "<RaxApplicationFrontendWindowProject>true</RaxApplicationFrontendWindowProject>");
        root.Write("bin/Skipped.csproj", "<RaxApplicationFrontendWindowProject>true</RaxApplicationFrontendWindowProject>");
        root.Write("node_modules/pkg/rax.json", "{}");
        root.Write(".git/rax.json", "{}");
        root.Write(".config/dotnet-tools.json", TranslationsManifest);

        var workspace = RaxWorkspace.Detect(root.Path);
        Check.Same(new[] { root.Full("App/App.csproj"), root.Full("a/b/c/d/Deep.csproj") }.OrderBy(path => path, StringComparer.Ordinal), workspace.SdkProjects);
        Check.Same(new[] { root.Full("translations/rax.json") }, workspace.TranslationsProjects);
        Check.Same(new[] { root.Full(".config/dotnet-tools.json") }, workspace.ToolManifests);
        Check.True(workspace.HasSdkProject && workspace.IsTranslationsWorkspace && workspace.IsRax, "both kinds");
    }

    [Test]
    public void Each_kind_alone_makes_a_rax_solution_and_others_do_not()
    {
        using (var root = new TempDirectory())
        {
            root.Write("src/rax.json", "{}");
            var workspace = RaxWorkspace.Detect(root.Path);
            Check.True(workspace.IsRax && workspace.IsTranslationsWorkspace && !workspace.HasSdkProject, "rax.json only");
        }
        using (var root = new TempDirectory())
        {
            root.Write("src/runic.json", "{}");  // rax-rename: keep
            Check.True(RaxWorkspace.Detect(root.Path).IsTranslationsWorkspace, "the former project file of Translations 0.16");
        }
        Check.True(RaxFiles.IsMessageFile("de.rmf2") && RaxFiles.IsMessageFile("de.ramf2") && RaxFiles.IsMessageFile("de.mf2") && !RaxFiles.IsMessageFile("de.json"), "message files of both families");  // rax-rename: keep
        using (var root = new TempDirectory())
        {
            root.Write("web/.config/dotnet-tools.json", TranslationsManifest);
            Check.True(RaxWorkspace.Detect(root.Path).IsTranslationsWorkspace, "a nested tool manifest");
        }
        using (var root = new TempDirectory())
        {
            root.Write(".config/dotnet-tools.json", """{ "tools": { "dotnet-ef": {} } }""");
            root.Write("App/App.csproj", """<PackageReference Include="RunicArtifex.Translations" />""");
            Check.True(!RaxWorkspace.Detect(root.Path).IsRax, "another tool and a Translations package reference only (the rule's build property covers that project)");
        }
        Check.True(!RaxWorkspace.Detect(Path.Combine(Path.GetTempPath(), "rax-missing-" + Guid.NewGuid())).IsRax, "a missing directory");
    }

    [Test]
    public void The_rule_context_names_every_term_and_loads_on_the_capability_build_property_and_content_type()
    {
        Check.Equal("SdkProject | FormerSdkProject | TranslationsBuild | FormerTranslationsBuild | MessageEditor", RaxActivation.RuleExpression);
        Check.Equal("SolutionHasProjectCapability:RaxApplication", RaxActivation.SdkProjectValue);
        Check.Equal("SolutionHasProjectBuildProperty:RaxTranslationsToolCommand=.", RaxActivation.TranslationsBuildValue);
        Check.Equal("SolutionHasProjectCapability:RunicApplication", RaxActivation.FormerSdkProjectValue);  // rax-rename: keep
        Check.Equal("SolutionHasProjectBuildProperty:RunicTranslationsToolCommand=.", RaxActivation.FormerTranslationsBuildValue);  // rax-rename: keep
        Check.Equal("ActiveEditorContentType:ramf2", RaxActivation.MessageEditorValue);
        // The language client's content type is the one the rule watches.
        string client = File.ReadAllText(Path.Combine(Paths.Extension, "LanguageClient.cs"));
        Check.True(client.Contains("[Export, Name(\"" + RaxActivation.MessageContentType + "\")"), "ramf2 content type");
        var guids = new[] { RaxActivation.RuleContext, RaxActivation.WorkspaceContext, RaxActivation.ProbePackage, RaxOutputPanes.SdkGuid, RaxOutputPanes.TranslationsGuid };
        foreach (string guid in guids) Check.True(Guid.TryParse(guid, out _), guid);
        Check.Equal(guids.Length, guids.Distinct(StringComparer.OrdinalIgnoreCase).Count(), "distinct GUIDs");
    }

    [Test]
    public void The_package_loads_only_on_the_rax_contexts_and_the_probe_on_every_solution()
    {
        string package = File.ReadAllText(Path.Combine(Paths.Extension, "RaxPackage.cs"));
        Check.True(!package.Contains("UICONTEXT."), "RaxPackage no longer autoloads on a VS context such as SolutionExists");
        Check.True(package.Contains("[ProvideUIContextRule(RaxActivation.RuleContext, RaxActivation.RuleName, RaxActivation.RuleExpression,"), "registers the rule");
        foreach (string term in new[] { "SdkProject", "FormerSdkProject", "TranslationsBuild", "FormerTranslationsBuild", "MessageEditor" })
            Check.True(package.Contains($"RaxActivation.{term}Term") && package.Contains($"RaxActivation.{term}Value"), term);
        Check.True(package.Contains("[ProvideAutoLoad(RaxActivation.RuleContext, PackageAutoLoadFlags.BackgroundLoad)]"), "rule autoload");
        Check.True(package.Contains("[ProvideAutoLoad(RaxActivation.WorkspaceContext, PackageAutoLoadFlags.BackgroundLoad)]"), "workspace autoload");

        string probe = File.ReadAllText(Path.Combine(Paths.Extension, "Activation", "RaxWorkspaceProbe.cs"));
        Check.True(probe.Contains("[ProvideAutoLoad(VSConstants.UICONTEXT.SolutionExistsAndFullyLoaded_string, PackageAutoLoadFlags.BackgroundLoad)]"), "probe autoload");
        Check.True(probe.Contains("[Guid(RaxActivation.ProbePackage)]") && probe.Contains("RaxWorkspace.Detect(") && probe.Contains("RaxActivation.WorkspaceContext"), "probe wiring");
    }

    [Test]
    public void The_rax_menu_is_visible_in_either_context()
    {
        XNamespace vsct = "http://schemas.microsoft.com/VisualStudio/2005-10-18/CommandTable";
        var table = XDocument.Load(Path.Combine(Paths.Extension, "Commands.vsct"));
        string Guid(string name) => ((string)table.Descendants(vsct + "GuidSymbol").Single(symbol => (string?)symbol.Attribute("name") == name).Attribute("value")!).Trim('{', '}');
        var items = table.Descendants(vsct + "VisibilityItem").Select(item => ((string)item.Attribute("id")!, Guid((string)item.Attribute("context")!))).ToList();
        Check.Same(new[] { ("RaxToolsMenu", RaxActivation.RuleContext), ("RaxToolsMenu", RaxActivation.WorkspaceContext) }, items);
        var menu = table.Descendants(vsct + "Menu").Single(element => (string?)element.Attribute("id") == "RaxToolsMenu");
        Check.Same(new[] { "DynamicVisibility", "DefaultInvisible" }, menu.Elements(vsct + "CommandFlag").Select(flag => flag.Value));
    }
}

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "runic-devkit-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string Full(string relative) => System.IO.Path.Combine(Path, relative.Replace('/', System.IO.Path.DirectorySeparatorChar));

    public void Write(string relative, string text)
    {
        string file = Full(relative);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
