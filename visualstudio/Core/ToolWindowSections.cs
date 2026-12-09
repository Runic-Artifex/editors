using System.Collections.Generic;

namespace RunicArtifex.DevKit.VisualStudio.Core;

/// <summary>The sections of the Runic Artifex tool window, in display order (PARITY §2.2: VS Code's four Runic Artifex views).</summary>
public enum RaxSection
{
    DevSession,
    ViewModels,
    Doctor,
    Translations,
}

public sealed class RaxSectionInfo
{
    internal RaxSectionInfo(RaxSection section, string title, bool sdkOnly, RaxSlice slice)
    {
        Section = section; Title = title; SdkOnly = sdkOnly; Slice = slice;
    }

    public RaxSection Section { get; }
    public string Title { get; }
    /// <summary>Shown only for a solution with a Runic Artifex SDK project; Translations-only solutions see the Translations section.</summary>
    public bool SdkOnly { get; }
    /// <summary>The slice that fills the section; until then it shows <see cref="ToolWindowSections.Placeholder"/>.</summary>
    public RaxSlice Slice { get; }
}

public static class ToolWindowSections
{
    public const string Caption = "Runic Artifex";

    public static IReadOnlyList<RaxSectionInfo> All { get; } = new[]
    {
        new RaxSectionInfo(RaxSection.DevSession, "Dev Session", sdkOnly: true, RaxSlice.Implemented),
        new RaxSectionInfo(RaxSection.ViewModels, "ViewModels", sdkOnly: true, RaxSlice.Implemented),
        new RaxSectionInfo(RaxSection.Doctor, "Doctor", sdkOnly: true, RaxSlice.Implemented),
        new RaxSectionInfo(RaxSection.Translations, "Translations", sdkOnly: false, RaxSlice.Implemented),
    };

    /// <summary>Whether the section shows, by <see cref="RaxActivation.ShowsSdkFeatures"/>.</summary>
    public static bool IsVisible(RaxSectionInfo section, bool scanned, int sdkProjects)
        => !section.SdkOnly || RaxActivation.ShowsSdkFeatures(scanned, sdkProjects);

    public static string Placeholder(RaxSectionInfo section) => $"{section.Title} is not available yet in this build of DevKit.";
}
