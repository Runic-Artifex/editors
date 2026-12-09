using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.Settings;

/// <summary>
/// Tools → Options → Runic Artifex DevKit → General: VS Code's <c>rax.dotnetPath</c>, <c>rax.translations.serverAssembly</c>
/// and <c>rax.translations.trace.server</c>. The deprecated <c>runicTranslations.*</c> settings have no counterpart:
/// Visual Studio never had them. Empty text options use <c>RAX_DOTNET</c> and <c>RAX_TRANSLATIONS_SERVER</c>.
/// </summary>
[ComVisible(true)]
[Guid("0e7b3d51-8a24-4c6f-9d13-6b5e2f8a7c90")]
public sealed class RaxOptionsPage : DialogPage
{
    /// <summary>
    /// Loads the options, then takes each one DevKit 0.24 stored while this page's own value is unset (D101.2,
    /// <see cref="FormerOptions"/>) and saves them as this page's. A failure keeps the loaded options.
    /// </summary>
    public override void LoadSettingsFromStorage()
    {
        base.LoadSettingsFromStorage();
        try
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            CarryOverFormerOptions();
        }
        catch (Exception error) when (!ErrorHandler.IsCriticalException(error))
        {
            ActivityLog.TryLogWarning(RaxPackage.Title, "Could not read the options of DevKit 0.24: " + error.Message);
        }
    }

    private void CarryOverFormerOptions()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (ServiceProvider.GlobalProvider.GetService(typeof(SVsSettingsManager)) is not IVsSettingsManager manager) return;
        ErrorHandler.ThrowOnFailure(manager.GetWritableSettingsStore((uint)__VsSettingsScope.SettingsScope_UserSettings, out var store));
        var former = FormerOptions.FormerCollections.Where(collection => Exists(store, collection)).ToList();
        if (former.Count == 0) return;
        bool readBefore = Exists(store, FormerOptions.MarkerCollection)
            && ErrorHandler.Succeeded(store.GetBoolOrDefault(FormerOptions.MarkerCollection, FormerOptions.MarkerProperty, 0, out int marker)) && marker != 0;
        var own = FormerOptions.Collections(GetType().FullName!).Where(collection => Exists(store, collection)).ToList();
        var values = FormerOptions.ToCarryOver(readBefore,
            name => own.Any(collection => HasProperty(store, collection, name)),
            name => former.Select(collection => Read(store, collection, name)).FirstOrDefault(value => value != null));
        if (values.Count > 0)
        {
            var properties = TypeDescriptor.GetProperties(this);
            foreach (var option in values)
            {
                if (properties[option.Key] is not { } property) continue;
                try { property.SetValue(this, property.Converter.ConvertFromInvariantString(option.Value)); }
                catch (Exception error) when (error is FormatException or ArgumentException or NotSupportedException)
                {
                    ActivityLog.TryLogWarning(RaxPackage.Title, $"Skipped DevKit 0.24's option {option.Key} ({option.Value}): {error.Message}");
                }
            }
            SaveSettingsToStorage();  // this page's collection only
        }
        if (!Exists(store, FormerOptions.MarkerCollection)) ErrorHandler.ThrowOnFailure(store.CreateCollection(FormerOptions.MarkerCollection));
        ErrorHandler.ThrowOnFailure(store.SetBool(FormerOptions.MarkerCollection, FormerOptions.MarkerProperty, 1));
    }

    private static bool Exists(IVsSettingsStore store, string collection)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return ErrorHandler.Succeeded(store.CollectionExists(collection, out int exists)) && exists != 0;
    }

    private static bool HasProperty(IVsSettingsStore store, string collection, string name)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return ErrorHandler.Succeeded(store.PropertyExists(collection, name, out int exists)) && exists != 0;
    }

    /// <summary>A stored option as text: Visual Studio 2026 stores text (<c>0*System.Int32*2</c>), the registry layout also numbers.</summary>
    private static string? Read(IVsSettingsStore store, string collection, string name)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (!HasProperty(store, collection, name)) return null;
        if (ErrorHandler.Succeeded(store.GetString(collection, name, out string text))) return text;
        return ErrorHandler.Succeeded(store.GetInt(collection, name, out int number)) ? number.ToString(CultureInfo.InvariantCulture) : null;
    }

    [Category("General")]
    [DisplayName(".NET executable")]
    [Description("The dotnet executable that runs the project-local Runic Artifex tools (dotnet rax, rax-translations). Empty uses the RAX_DOTNET environment variable, else dotnet on the PATH. Applies when the language server next starts.")]
    [DefaultValue("")]
    public string DotnetPath { get; set; } = "";

    [Category("Translations language server")]
    [DisplayName("Language server assembly")]
    [Description("Optional compiled Runic Artifex Translations tool DLL (RunicArtifex.Translations.Tool.dll), absolute or relative to the solution directory, for Translations SDK development. Empty uses the RAX_TRANSLATIONS_SERVER environment variable, else dotnet tool run rax-translations. Applies when the language server next starts.")]
    [DefaultValue("")]
    public string ServerAssembly { get; set; } = "";

    [Category("Translations language server")]
    [DisplayName("Trace")]
    [Description("Traces the communication with the Runic Artifex language server in the Runic Artifex Translations Output pane: Off, Messages (one line per message) or Verbose (with each message's JSON). Applies at once.")]
    [DefaultValue(LspTraceLevel.Off)]
    public LspTraceLevel Trace { get; set; } = LspTraceLevel.Off;

    /// <summary>The options, loading the package first if only the language client (MEF) runs so far.</summary>
    internal static async Task<RaxOptionsPage> GetAsync(CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var shell = await AsyncServiceProvider.GlobalProvider.GetServiceAsync(typeof(SVsShell)) as IVsShell
            ?? throw new InvalidOperationException("Visual Studio shell service is unavailable.");
        var guid = new Guid(RaxPackage.PackageGuid);
        if (ErrorHandler.Failed(shell.IsPackageLoaded(ref guid, out IVsPackage loaded)) || loaded == null)
            ErrorHandler.ThrowOnFailure(shell.LoadPackage(ref guid, out loaded));
        return ((RaxPackage)loaded).Options;
    }
}
