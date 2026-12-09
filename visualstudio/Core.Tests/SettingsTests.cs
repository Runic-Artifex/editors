using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TUnit.Core;

namespace RunicArtifex.DevKit.VisualStudio.Core.Tests;

/// <summary>Tools → Options → Runic Artifex DevKit and its environment-variable fallbacks.</summary>
public class SettingsTests
{
    [Test]
    public void The_options_of_DevKit_024_are_found_where_Visual_Studio_kept_them()
    {
        // Visual Studio keeps a DialogPage's options under its type name: 2026 in its private settings, older in DialogPage\.
        Check.Equal("RunicArtifex.DevKit.VisualStudio.Settings.RunicOptionsPage", RaxSettings.FormerOptionsPageType);  // rax-rename: keep
        Check.Equal(@"ApplicationPrivateSettings\RunicArtifex\DevKit\VisualStudio\Settings\RunicOptionsPage", FormerOptions.FormerCollections[0]);  // rax-rename: keep
        Check.Equal(@"DialogPage\RunicArtifex.DevKit.VisualStudio.Settings.RunicOptionsPage", FormerOptions.FormerCollections[1]);  // rax-rename: keep
        Check.Equal(@"ApplicationPrivateSettings\RunicArtifex\DevKit\VisualStudio\Settings\RaxOptionsPage", FormerOptions.Collections("RunicArtifex.DevKit.VisualStudio.Settings.RaxOptionsPage")[0]);
        Check.Equal("DotnetPath,ServerAssembly,Trace", string.Join(",", FormerOptions.Names), "every option DevKit 0.24's page had");
    }

    [Test]
    public void A_stored_option_is_read_without_its_type_prefix()
    {
        // The values Visual Studio 18.12 stored for DevKit 0.24 on the test machine (editors#96).
        Check.Equal(@"C:\Program Files\dotnet\dotnet.exe", FormerOptions.StoredValue(@"0*System.String*C:\Program Files\dotnet\dotnet.exe"));
        Check.Equal("2", FormerOptions.StoredValue("0*System.Int32*2"));
        Check.Equal("", FormerOptions.StoredValue("0*System.String*"));
        Check.Equal("a*b", FormerOptions.StoredValue("0*System.String*a*b"), "only the prefix is removed");
        Check.Equal("Verbose", FormerOptions.StoredValue("Verbose"), "the registry layout stores the value itself");
        Check.Equal(@"C:\dotnet\dotnet.exe", FormerOptions.StoredValue(@"C:\dotnet\dotnet.exe"));
    }

    [Test]
    public void The_options_of_DevKit_024_apply_while_the_page_has_none_of_its_own()
    {
        var former = new Dictionary<string, string> { ["DotnetPath"] = @"0*System.String*C:\dotnet\dotnet.exe", ["Trace"] = "0*System.Int32*2" };
        string? Former(string name) => former.TryGetValue(name, out string? value) ? value : null;

        var all = FormerOptions.ToCarryOver(readBefore: false, isSet: _ => false, Former);
        Check.Equal(@"DotnetPath=C:\dotnet\dotnet.exe;Trace=2", string.Join(";", all.Select(option => $"{option.Key}={option.Value}")), "ServerAssembly was not stored, so it is not taken");

        var some = FormerOptions.ToCarryOver(readBefore: false, isSet: name => name == "DotnetPath", Former);
        Check.Equal("Trace=2", string.Join(";", some.Select(option => $"{option.Key}={option.Value}")), "a value the page stored wins, also an empty one");

        Check.Equal(0, FormerOptions.ToCarryOver(readBefore: true, isSet: _ => false, Former).Count, "once read, an option reset to its default stays reset");
        Check.Equal(0, FormerOptions.ToCarryOver(readBefore: false, isSet: _ => false, _ => null).Count, "nothing stored by DevKit 0.24");
    }

    [Test]
    public void The_variables_of_DevKit_024_apply_while_the_new_ones_are_not_set()
    {
        var environment = new Dictionary<string, string> { ["RUNIC_DOTNET"] = "/0.24/dotnet", ["RUNIC_TRANSLATIONS_SERVER"] = "/0.24/server.dll" };  // rax-rename: keep
        string? Read(string name) => environment.TryGetValue(name, out string? value) ? value : null;
        Check.Equal(("/0.24/dotnet", "RUNIC_DOTNET"), RaxSettings.Variable(RaxSettings.DotnetVariable, Read));  // rax-rename: keep
        var former = RaxSettings.ServerAssembly("", RaxSettings.Variable(RaxSettings.ServerAssemblyVariable, Read), null)!;
        Check.Equal("/0.24/server.dll", former.Path);
        Check.Equal("RUNIC_TRANSLATIONS_SERVER", former.Source, "messages name the variable that was set");  // rax-rename: keep
        environment["RAX_DOTNET"] = "/0.25/dotnet"; environment["RAX_TRANSLATIONS_SERVER"] = " ";
        Check.Equal(("/0.25/dotnet", "RAX_DOTNET"), RaxSettings.Variable(RaxSettings.DotnetVariable, Read));
        Check.Equal("RUNIC_TRANSLATIONS_SERVER", RaxSettings.Variable(RaxSettings.ServerAssemblyVariable, Read).Name, "a blank new variable is not set");  // rax-rename: keep
        Check.Equal((null, "WEBVIEW2_USER_DATA_FOLDER"), RaxSettings.Variable("WEBVIEW2_USER_DATA_FOLDER", Read));
    }

    [Test]
    public void The_dotnet_option_wins_then_RAX_DOTNET_then_dotnet()
    {
        Check.Equal("/opt/dotnet/dotnet", RaxSettings.Dotnet(" /opt/dotnet/dotnet ", "/env/dotnet"));
        Check.Equal("/env/dotnet", RaxSettings.Dotnet("", "/env/dotnet"));
        Check.Equal("/env/dotnet", RaxSettings.Dotnet("   ", "/env/dotnet"));
        Check.Equal("dotnet", RaxSettings.Dotnet(null, null));
        Check.Equal("dotnet", RaxSettings.Dotnet("", ""));
    }

    [Test]
    public void The_server_assembly_option_is_absolute_or_relative_to_the_solution()
    {
        string solution = Path.Combine(Path.GetTempPath(), "rax-solution");
        string absolute = Path.Combine(Path.GetTempPath(), "server", "RunicArtifex.Translations.Tool.dll");

        var relative = RaxSettings.ServerAssembly(Path.Combine("..", "server", "RunicArtifex.Translations.Tool.dll"), "/env/server.dll", solution)!;
        Check.Equal(Path.GetFullPath(absolute), relative.Path, "relative to the solution directory");
        Check.Equal(RaxSettings.ServerAssemblyOption, relative.Source);
        Check.Equal("Tools > Options > Runic Artifex DevKit > General > Language server assembly", relative.Source);

        Check.Equal(absolute, RaxSettings.ServerAssembly(absolute, null, null)!.Path);

        var environment = RaxSettings.ServerAssembly("", "/env/server.dll", solution)!;
        Check.Equal("/env/server.dll", environment.Path, "RAX_TRANSLATIONS_SERVER is used as given; the launch checks it is absolute");
        Check.Equal("RAX_TRANSLATIONS_SERVER", environment.Source);

        Check.True(RaxSettings.ServerAssembly(" ", null, solution) == null, "no setting runs the local tool");
    }

    [Test]
    public void A_relative_server_assembly_needs_an_open_solution()
    {
        try
        {
            RaxSettings.ServerAssembly("server.dll", null, null);
            throw new Exception("no error");
        }
        catch (InvalidOperationException error)
        {
            Check.True(error.Message.Contains("is relative (server.dll)"), error.Message);
        }
    }

    [Test]
    public void Trace_levels_match_VS_Code()
    {
        Check.Same(new[] { "Off", "Messages", "Verbose" }, Enum.GetNames<LspTraceLevel>());
        Check.Equal(LspTraceLevel.Verbose, RaxSettings.ParseTrace("verbose"));
        Check.Equal(LspTraceLevel.Messages, RaxSettings.ParseTrace(" Messages "));
        Check.Equal(LspTraceLevel.Off, RaxSettings.ParseTrace("loud"));
        Check.Equal(LspTraceLevel.Off, RaxSettings.ParseTrace("7"));
        Check.Equal(LspTraceLevel.Off, RaxSettings.ParseTrace(null));
    }

    [Test]
    public void The_options_page_has_the_three_settings_with_their_defaults()
    {
        string page = File.ReadAllText(Path.Combine(Paths.Extension, "Settings", "RaxOptionsPage.cs"));
        foreach (string property in new[] { "public string DotnetPath { get; set; } = \"\";", "public string ServerAssembly { get; set; } = \"\";", "public LspTraceLevel Trace { get; set; } = LspTraceLevel.Off;" })
            Check.True(page.Contains(property), property);
        string package = File.ReadAllText(Path.Combine(Paths.Extension, "RaxPackage.cs"));
        Check.True(package.Contains("[ProvideOptionPage(typeof(RaxOptionsPage), RaxSettings.OptionsCategory, RaxSettings.OptionsPage"), "the package registers the page");
        Check.Equal("Runic Artifex DevKit", RaxPackage_Title(package));
    }

    private static string RaxPackage_Title(string package)
    {
        const string marker = "public const string Title = \"";
        int start = package.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        return package.Substring(start, package.IndexOf('"', start) - start);
    }
}

internal static class Paths
{
    public static readonly string Extension = Find();

    private static string Find()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            string candidate = Path.Combine(directory.FullName, "visualstudio");
            if (File.Exists(Path.Combine(candidate, "Commands.vsct"))) return candidate;
        }
        throw new InvalidOperationException("visualstudio/Commands.vsct not found above " + AppContext.BaseDirectory);
    }
}
