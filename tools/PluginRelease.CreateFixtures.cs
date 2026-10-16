// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for CreateFixtures.</summary>
    /// <param name="directory">The directory value.</param>
    /// <param name="version">The version value.</param>
    /// <param name="vsix">The vsix value.</param>
    /// <param name="unsignedZip">The unsignedZip value.</param>
    private static void CreateFixtures(string directory, string version, string vsix, string unsignedZip)
    {
        var hostFiles = new List<string> { HostAssembly, "RPF.Designer.Host.runtimeconfig.json", "RPF.Designer.Host.deps.json", "RPF.Wpf.Skia.dll", "RPF.Xaml.Compiler.dll" };
        foreach (var runtime in new[] { "win-x64", "win-arm64", "linux-x64", "linux-arm64", "osx" })
        {
            foreach (var native in new[] { "SkiaSharp", "HarfBuzzSharp" })
            {
                hostFiles.Add($"runtimes/{runtime}/native/{native}.fixture");
            }
        }

        using (var archive = ZipFile.Open(vsix, ZipArchiveMode.Create))
        {
            _ = archive.CreateEntry("extension/host/runtimes/");
            foreach (var name in hostFiles)
            {
                WriteEntry(archive, $"extension/host/{name}", "fixture");
            }

            AddDocuments(archive, "extension/", "RPF.VSCode");
            WriteEntry(archive, "extension/package.json", $"{{\"name\":\"rpf-xaml-designer\",\"version\":\"{version.Split('-')[0]}\"}}");
            _ = archive.CreateEntryFromFile(Path.Combine(Root, "assets/branding/rpf-icon.png"), "extension/media/icon.png");
        }

        var pluginJar = Path.Combine(directory, "fixture.jar");
        using (var archive = ZipFile.Open(pluginJar, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "META-INF/plugin.xml", $"<idea-plugin><version>{version}</version></idea-plugin>");
            _ = archive.CreateEntryFromFile(Path.Combine(Root, "assets/branding/rpf-icon.svg"), "META-INF/pluginIcon.svg");
            _ = archive.CreateEntryFromFile(Path.Combine(Root, "assets/branding/rpf-icon.svg"), "META-INF/pluginIcon_dark.svg");
            _ = archive.CreateEntryFromFile(Path.Combine(Root, "assets/branding/rpf-icon-32.svg"), "icons/rpf.svg");
        }

        using var distribution = ZipFile.Open(unsignedZip, ZipArchiveMode.Create);
        _ = distribution.CreateEntry("rpf/host/runtimes/");
        foreach (var name in hostFiles)
        {
            WriteEntry(distribution, $"rpf/host/{name}", "fixture");
        }

        AddDocuments(distribution, "rpf/", "RPF.Rider");
        _ = distribution.CreateEntryFromFile(pluginJar, "rpf/lib/plugin.jar");
    }
}
