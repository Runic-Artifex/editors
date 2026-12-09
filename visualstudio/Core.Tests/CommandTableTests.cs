using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using TUnit.Core;

namespace RunicArtifex.DevKit.VisualStudio.Core.Tests;

/// <summary>
/// Commands.vsct, <see cref="RaxCommandCatalog"/> and the handler files describe the same command table. The
/// Visual Studio project builds only on Windows, so these checks read its sources.
/// </summary>
public class CommandTableTests
{
    private static readonly XNamespace Vsct = "http://schemas.microsoft.com/VisualStudio/2005-10-18/CommandTable";
    private static readonly string Extension = FindExtensionDirectory();
    private static readonly XDocument Table = XDocument.Load(Path.Combine(Extension, "Commands.vsct"));

    private static string FindExtensionDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            string candidate = Path.Combine(directory.FullName, "visualstudio");
            if (File.Exists(Path.Combine(candidate, "Commands.vsct"))) return candidate;
        }
        throw new InvalidOperationException("visualstudio/Commands.vsct not found above " + AppContext.BaseDirectory);
    }

    private static XElement CommandSet() => Table.Descendants(Vsct + "GuidSymbol").Single(symbol => (string?)symbol.Attribute("name") == "guidRaxCommands");

    private static Dictionary<string, int> Symbols() => CommandSet().Elements(Vsct + "IDSymbol").ToDictionary(
        symbol => (string)symbol.Attribute("name")!, symbol => int.Parse(((string)symbol.Attribute("value")!).Substring(2), NumberStyles.HexNumber));

    private static IEnumerable<XElement> Buttons() => Table.Descendants(Vsct + "Button");

    private static IEnumerable<(string File, string Text)> Sources() => Directory.EnumerateFiles(Extension, "*.cs", SearchOption.AllDirectories)
        .Where(file => !Path.GetRelativePath(Extension, file).Split(Path.DirectorySeparatorChar).Any(part => part is "Core" or "Core.Tests" or "test" or "bin" or "obj"))
        .Select(file => (Path.GetRelativePath(Extension, file), File.ReadAllText(file)));

    [Test]
    public void The_catalog_has_unique_ids_symbols_and_titles()
    {
        Check.Equal(RaxCommandCatalog.All.Count, RaxCommandCatalog.All.Select(command => command.Id).Distinct().Count(), "duplicate ids");
        Check.Equal(RaxCommandCatalog.All.Count, RaxCommandCatalog.All.Select(command => command.Symbol).Distinct().Count(), "duplicate symbols");
        // Every RaxCommandIds constant except the toolbar is a catalog command under its own name.
        var constants = typeof(RaxCommandIds).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(int) && field.Name != nameof(RaxCommandIds.ToolWindowToolbar))
            .ToDictionary(field => field.Name, field => (int)field.GetValue(null)!);
        Check.Same(constants.OrderBy(pair => pair.Key), RaxCommandCatalog.All.ToDictionary(command => command.Symbol, command => command.Id).OrderBy(pair => pair.Key));
        Check.Equal("Start dotnet rax dev is not available yet in this build of DevKit.", RaxCommandCatalog.NotAvailableYet(RaxCommandIds.StartDev));
    }

    [Test]
    public void The_vsct_declares_exactly_the_catalog_with_the_same_ids_and_guids()
    {
        Check.Equal(RaxCommandIds.CommandSet, ((string)CommandSet().Attribute("value")!).Trim('{', '}'));
        var package = Table.Descendants(Vsct + "GuidSymbol").Single(symbol => (string?)symbol.Attribute("name") == "guidRaxPackage");
        string packageClass = File.ReadAllText(Path.Combine(Extension, "RaxPackage.cs"));
        Check.True(packageClass.Contains($"PackageGuid = \"{((string)package.Attribute("value")!).Trim('{', '}')}\""), "RaxPackage.PackageGuid differs from guidRaxPackage");

        var symbols = Symbols();
        foreach (var command in RaxCommandCatalog.All)
            Check.True(symbols.TryGetValue(command.Symbol, out int id) && id == command.Id, $"{command.Symbol} = 0x{command.Id:X4} in Commands.vsct");
        Check.Equal(RaxCommandIds.ToolWindowToolbar, symbols[nameof(RaxCommandIds.ToolWindowToolbar)]);
        Check.Same(RaxCommandCatalog.All.Select(command => command.Symbol).OrderBy(id => id, StringComparer.Ordinal),
            Buttons().Select(button => (string)button.Attribute("id")!).OrderBy(id => id, StringComparer.Ordinal));
        Check.Equal(symbols.Count, symbols.Values.Distinct().Count(), "duplicate IDSymbol values");
    }

    [Test]
    public void Each_button_has_its_title_a_stable_canonical_name_and_hides_while_a_stub()
    {
        foreach (var command in RaxCommandCatalog.All)
        {
            var button = Buttons().Single(element => (string)element.Attribute("id")! == command.Symbol);
            var strings = button.Element(Vsct + "Strings")!;
            Check.Equal(command.Title, (string?)strings.Element(Vsct + "ButtonText"), command.Symbol);
            // Every command is RunicArtifex.<symbol> (D101.5), Runic MF2 Translations' two former ones too.
            Check.Equal("." + (command.CanonicalName ?? "RunicArtifex." + command.Symbol), (string?)strings.Element(Vsct + "CanonicalName"), command.Symbol);
            var flags = button.Elements(Vsct + "CommandFlag").Select(flag => flag.Value).ToList();
            Check.True(flags.Contains("DynamicVisibility"), command.Symbol + " lacks DynamicVisibility");
            // Stubs and Runic Artifex SDK commands stay hidden until the package shows them.
            Check.Equal(command.Slice != RaxSlice.Implemented || command.SdkOnly, flags.Contains("DefaultInvisible"), command.Symbol + ": a stub or SDK command is DefaultInvisible");
        }
        // D101.5: 0.24's names are renamed without a fallback (Visual Studio allows one name per command).
        var names = Buttons().Select(button => (string)button.Element(Vsct + "Strings")!.Element(Vsct + "CanonicalName")!).ToList();
        Check.True(names.All(name => name.StartsWith(".RunicArtifex.", StringComparison.Ordinal)), string.Join(", ", names));
    }

    [Test]
    public void Every_command_and_group_is_placed_and_every_parent_exists()
    {
        var symbols = Symbols();
        var parents = Table.Descendants(Vsct + "Parent")
            .Where(parent => (string?)parent.Attribute("guid") == "guidRaxCommands").Select(parent => (string)parent.Attribute("id")!).ToList();
        foreach (string parent in parents) Check.True(symbols.ContainsKey(parent), parent + " is not declared");
        foreach (var group in Table.Descendants(Vsct + "Group"))
            Check.True(group.Element(Vsct + "Parent") != null, (string)group.Attribute("id")! + " has no parent");
        foreach (var command in RaxCommandCatalog.All)
            Check.True(Buttons().Single(element => (string)element.Attribute("id")! == command.Symbol).Element(Vsct + "Parent") != null, command.Symbol + " has no parent");
        // The tool window toolbar has the groups of PARITY §3, each with at least one command.
        var toolbarGroups = Table.Descendants(Vsct + "Group")
            .Where(group => (string?)group.Element(Vsct + "Parent")?.Attribute("id") == "ToolWindowToolbar").Select(group => (string)group.Attribute("id")!).ToList();
        Check.Same(new[] { "ToolbarDevGroup", "ToolbarDebugGroup", "ToolbarDoctorGroup", "ToolbarViewModelsGroup", "ToolbarTranslationsGroup", "ToolbarOutputGroup" }, toolbarGroups);
        foreach (string group in toolbarGroups) Check.True(parents.Contains(group), group + " is empty");
        // A group's parent is a menu: Visual Studio never shows a group placed in a group (IDG_…), as 0.22.0.1000's
        // View > Other Windows group was.
        foreach (var group in Table.Descendants(Vsct + "Group"))
            Check.True(!((string)group.Element(Vsct + "Parent")!.Attribute("id")!).StartsWith("IDG_", StringComparison.Ordinal), (string)group.Attribute("id")! + " has a group as its parent");
        // View > Other Windows > Runic Artifex opens the tool window: the button sits in that submenu's own group.
        var placements = Table.Descendants(Vsct + "CommandPlacement").Where(placement => (string?)placement.Attribute("id") == nameof(RaxCommandIds.ShowToolWindow));
        Check.True(placements.Any(placement => placement.Element(Vsct + "Parent") is { } parent
            && (string?)parent.Attribute("guid") == "guidSHLMainMenu" && (string?)parent.Attribute("id") == "IDG_VS_WNDO_OTRWNDWS1"), "ShowToolWindow is not in View > Other Windows");
        Check.True(!Buttons().Single(element => (string)element.Attribute("id")! == nameof(RaxCommandIds.ShowToolWindow)).Elements(Vsct + "CommandFlag").Any(flag => flag.Value == "DefaultInvisible"),
            "View > Other Windows > Runic Artifex shows before the package loads");
    }

    [Test]
    public void The_rax_sdk_commands_show_only_with_a_rax_sdk_project()
    {
        Check.Same(new[]
        {
            nameof(RaxCommandIds.StartDev), nameof(RaxCommandIds.StartDevNoWindow), nameof(RaxCommandIds.StopDev),
            nameof(RaxCommandIds.OpenDevServer), nameof(RaxCommandIds.OpenSessionFile), nameof(RaxCommandIds.ShowSdkOutput),
            nameof(RaxCommandIds.RunDoctor), nameof(RaxCommandIds.RefreshViewModels), nameof(RaxCommandIds.DebugWindow),
            nameof(RaxCommandIds.AttachToPage),
        }, RaxCommandCatalog.All.Where(command => command.SdkOnly).Select(command => command.Symbol));
        foreach (var command in RaxCommandCatalog.All)
        {
            Check.True(RaxCommandCatalog.IsVisible(command.Id, scanned: true, sdkProjects: 1), command.Symbol + " with an SDK project");
            Check.Equal(!command.SdkOnly, RaxCommandCatalog.IsVisible(command.Id, scanned: true, sdkProjects: 0), command.Symbol + " in a Translations-only solution");
            Check.Equal(!command.SdkOnly, RaxCommandCatalog.IsVisible(command.Id, scanned: false, sdkProjects: 0), command.Symbol + " before the scan");
        }
        // The registrar applies the rule after each handler's own status.
        string registrar = File.ReadAllText(Path.Combine(Extension, "Commands", "CommandRegistrar.cs"));
        Check.True(registrar.Contains("RaxCommandCatalog.IsVisible(handler.Id"), "CommandRegistrar applies RaxCommandCatalog.IsVisible");
    }

    [Test]
    public void Every_command_has_exactly_one_handler_file_and_stubs_match_the_catalog()
    {
        var handlers = Sources().SelectMany(source => Regex.Matches(source.Text, @"public override int Id => RaxCommandIds\.(\w+);")
            .Select(match => (Symbol: match.Groups[1].Value, source.File, Stub: source.Text.Contains(": NotAvailableYetHandler")))).ToList();
        foreach (var command in RaxCommandCatalog.All)
        {
            var found = handlers.Where(handler => handler.Symbol == command.Symbol).ToList();
            Check.Equal(1, found.Count, $"{command.Symbol} needs exactly one handler, found {string.Join(", ", found.Select(handler => handler.File))}");
            Check.Equal(command.Slice != RaxSlice.Implemented, found[0].Stub, $"{found[0].File}: a stub until {command.Slice}");
            Check.Equal(command.Symbol + "Command.cs", Path.GetFileName(found[0].File));
        }
        Check.Equal(RaxCommandCatalog.All.Count, handlers.Count, "handlers outside the catalog");
    }

    [Test]
    public void The_tool_window_has_the_four_sections_each_in_its_own_file()
    {
        Check.Same(new[] { "Dev Session", "ViewModels", "Doctor", "Translations" }, ToolWindowSections.All.Select(section => section.Title));
        Check.Same(new[] { RaxSection.Translations }, ToolWindowSections.All.Where(section => !section.SdkOnly).Select(section => section.Section));
        // A Translations-only solution, and any solution before its projects are read, sees the Translations section alone.
        Check.Same(new[] { RaxSection.Translations }, ToolWindowSections.All.Where(section => ToolWindowSections.IsVisible(section, scanned: true, sdkProjects: 0)).Select(section => section.Section));
        Check.Same(new[] { RaxSection.Translations }, ToolWindowSections.All.Where(section => ToolWindowSections.IsVisible(section, scanned: false, sdkProjects: 0)).Select(section => section.Section));
        Check.Same(Enum.GetValues<RaxSection>(), ToolWindowSections.All.Where(section => ToolWindowSections.IsVisible(section, scanned: true, sdkProjects: 2)).Select(section => section.Section));
        Check.Same(Enum.GetValues<RaxSection>(), ToolWindowSections.All.Select(section => section.Section));
        var sections = Sources().SelectMany(source => Regex.Matches(source.Text, @"public override RaxSection Section => RaxSection\.(\w+);")
            .Select(match => (Section: match.Groups[1].Value, source.File))).ToList();
        foreach (var info in ToolWindowSections.All)
            Check.Same(new[] { info.Section + "Section.cs" }, sections.Where(section => section.Section == info.Section.ToString()).Select(section => Path.GetFileName(section.File)));
        Check.Equal("ViewModels is not available yet in this build of DevKit.", ToolWindowSections.Placeholder(ToolWindowSections.All[1]));
    }
}
