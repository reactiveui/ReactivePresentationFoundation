// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for CopyBranding.</summary>
    private static void CopyBranding()
    {
        foreach (var (source, destination) in new[]
        {
            ("rpf-icon.png", Path.Combine(VsCode, "media", "icon.png")),
            (BrandingSvg, Path.Combine(Rider, "src/main/resources/META-INF/pluginIcon.svg")),
            (BrandingSvg, Path.Combine(Rider, "src/main/resources/META-INF/pluginIcon_dark.svg")),
            ("rpf-icon-32.svg", Path.Combine(Rider, "src/main/resources/icons/rpf.svg")),
        })
        {
            File.Copy(Path.Combine(Root, "assets", "branding", source), destination, overwrite: true);
        }
    }
}
