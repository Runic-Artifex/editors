using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace RunicArtifex.DevKit.VisualStudio.Core;

/// <summary>
/// The Tools → Options values that DevKit 0.24 stored (D101.2, through 1.0.x). Visual Studio keeps a <c>DialogPage</c>'s
/// options under the page's type name: Visual Studio 2026 in <c>ApplicationPrivateSettings\&lt;namespace&gt;\&lt;type&gt;</c>,
/// each value as <c>0*&lt;.NET type&gt;*&lt;value&gt;</c>; older versions in <c>DialogPage\&lt;full type name&gt;</c>. The
/// renamed page doesn't see 0.24's values there, and a <c>SettingsRegistryPath</c> doesn't move them in Visual Studio 2026
/// (editors#96). So the page reads each option 0.24 stored while its own value is unset, saves its own collection, and
/// never writes the former one (D090.1). A marker records that this was done, so an option later reset to its
/// default stays reset.
/// </summary>
public static class FormerOptions
{
    /// <summary>DevKit's own settings collection for the marker, next to <c>RaxDevKit\Debugging</c>.</summary>
    public const string MarkerCollection = @"RaxDevKit\Options";
    public const string MarkerProperty = "FormerOptionsRead";

    /// <summary>The options of DevKit 0.24's page (<see cref="RaxSettings.FormerOptionsPageType"/>), all three of them.</summary>
    public static readonly IReadOnlyList<string> Names = new[] { "DotnetPath", "ServerAssembly", "Trace" };

    /// <summary>Where Visual Studio keeps the options of a page type: Visual Studio 2026's private settings, then the registry layout.</summary>
    public static IReadOnlyList<string> Collections(string typeFullName)
        => new[] { @"ApplicationPrivateSettings\" + typeFullName.Replace('.', '\\'), @"DialogPage\" + typeFullName };

    /// <summary>Where DevKit 0.24's page kept its options.</summary>
    public static IReadOnlyList<string> FormerCollections => Collections(RaxSettings.FormerOptionsPageType);

    private static readonly Regex TypedValue = new(@"^\d+\*[^*]*\*", RegexOptions.CultureInvariant);

    /// <summary>
    /// The value of a stored option: <c>0*System.String*C:\dotnet\dotnet.exe</c> is <c>C:\dotnet\dotnet.exe</c>,
    /// <c>0*System.Int32*2</c> is <c>2</c>; a value without the prefix (the registry layout) is the value itself.
    /// </summary>
    public static string StoredValue(string stored)
    {
        var match = TypedValue.Match(stored);
        return match.Success ? stored.Substring(match.Length) : stored;
    }

    /// <summary>
    /// The options to take from DevKit 0.24, by name: each one that 0.24 stored (<paramref name="former"/>, the stored
    /// text) and that is not set in the page's own collection (<paramref name="isSet"/>). None once they were read before.
    /// </summary>
    public static IReadOnlyDictionary<string, string> ToCarryOver(bool readBefore, Func<string, bool> isSet, Func<string, string?> former)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (readBefore) return result;
        foreach (string name in Names)
        {
            if (isSet(name)) continue;
            if (former(name) is { } stored) result[name] = StoredValue(stored);
        }
        return result;
    }
}
