using System;
using System.IO;

namespace RunicArtifex.DevKit.VisualStudio.Core;

/// <summary>How much of the communication with the language server the Translations Output pane shows (VS Code's <c>rax.translations.trace.server</c>).</summary>
public enum LspTraceLevel
{
    Off,
    Messages,
    Verbose,
}

/// <summary>
/// Tools → Options → Runic Artifex DevKit, the Visual Studio counterparts of VS Code's <c>rax.*</c> settings (PARITY §5).
/// Empty text options fall back to the environment variables the extension read before it had options.
/// </summary>
public static class RaxSettings
{
    public const string OptionsCategory = "Runic Artifex DevKit";
    public const string OptionsPage = "General";
    public const string DotnetVariable = "RAX_DOTNET";
    public const string ServerAssemblyVariable = "RAX_TRANSLATIONS_SERVER";
    public const string DefaultDotnet = "dotnet";
    /// <summary>The variables' names in DevKit 0.24, read while the new one is not set, through 1.0.x (D101.2).</summary>
    public const string FormerDotnetVariable = "RUNIC_DOTNET";  // rax-rename: keep
    public const string FormerServerAssemblyVariable = "RUNIC_TRANSLATIONS_SERVER";  // rax-rename: keep

    /// <summary>
    /// Where the options page keeps its values in Visual Studio's user settings. A <c>DialogPage</c> stores them under
    /// <c>DialogPage\&lt;its type's full name&gt;</c>, and DevKit 0.24's page had the former type name; the page keeps
    /// that collection, so a user's options carry over (D101.2, through 1.0.x and beyond: the name is never shown).
    /// </summary>
    public const string OptionsStorage = @"DialogPage\RunicArtifex.DevKit.VisualStudio.Settings.RunicOptionsPage";  // rax-rename: keep

    /// <summary>Where the server assembly option is set, as messages name it.</summary>
    public const string ServerAssemblyOption = "Tools > Options > " + OptionsCategory + " > " + OptionsPage + " > Language server assembly";

    /// <summary>
    /// One of the extension's environment variables (<see cref="DotnetVariable"/>, <see cref="ServerAssemblyVariable"/>): its
    /// value, else the value of its DevKit 0.24 name, with the name it came from (messages name it).
    /// </summary>
    public static (string? Value, string Name) Variable(string name, Func<string, string?>? read = null)
    {
        read ??= Environment.GetEnvironmentVariable;
        string? former = name == DotnetVariable ? FormerDotnetVariable : name == ServerAssemblyVariable ? FormerServerAssemblyVariable : null;
        string? value = read(name);
        return NonEmpty(value) == null && former != null && NonEmpty(read(former)) != null ? (read(former), former) : (value, name);
    }

    /// <summary><c>rax.dotnetPath</c>: the option, else <c>RAX_DOTNET</c>, else <c>dotnet</c> on the PATH.</summary>
    public static string Dotnet(string? option, string? environment)
        => NonEmpty(option) ?? NonEmpty(environment) ?? DefaultDotnet;

    /// <summary>
    /// <c>rax.translations.serverAssembly</c>: the option (absolute, or relative to the solution directory, as VS Code's
    /// is relative to the workspace folder), else <c>RAX_TRANSLATIONS_SERVER</c> (absolute). Null runs the local tool.
    /// </summary>
    public static ServerAssemblySetting? ServerAssembly(string? option, string? environment, string? solutionDirectory)
        => ServerAssembly(option, (environment, ServerAssemblyVariable), solutionDirectory);

    /// <summary>The same, with the environment variable's value and the name it came from (<see cref="Variable"/>).</summary>
    public static ServerAssemblySetting? ServerAssembly(string? option, (string? Value, string Name) environment, string? solutionDirectory)
    {
        if (NonEmpty(option) is { } path)
        {
            if (!Path.IsPathRooted(path))
            {
                if (string.IsNullOrEmpty(solutionDirectory))
                    throw new InvalidOperationException($"{ServerAssemblyOption} is relative ({path}), but no solution is open to resolve it against.");
                path = Path.GetFullPath(Path.Combine(solutionDirectory!, path));
            }
            return new ServerAssemblySetting(path, ServerAssemblyOption);
        }
        return NonEmpty(environment.Value) is { } variable ? new ServerAssemblySetting(variable, environment.Name) : null;
    }

    /// <summary>Parses a stored trace level; unknown text is <see cref="LspTraceLevel.Off"/>.</summary>
    public static LspTraceLevel ParseTrace(string? value)
        => Enum.TryParse(value?.Trim(), ignoreCase: true, out LspTraceLevel level) && Enum.IsDefined(typeof(LspTraceLevel), level) ? level : LspTraceLevel.Off;

    private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value!.Trim();
}

/// <summary>A configured language server assembly and the setting it came from.</summary>
public sealed class ServerAssemblySetting
{
    internal ServerAssemblySetting(string path, string source) { Path = path; Source = source; }

    public string Path { get; }
    /// <summary><see cref="RaxSettings.ServerAssemblyOption"/> or <see cref="RaxSettings.ServerAssemblyVariable"/>.</summary>
    public string Source { get; }
}
