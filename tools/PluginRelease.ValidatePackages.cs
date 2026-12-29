// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for ValidatePackages.</summary>
    /// <param name="directory">The directory value.</param>
    /// <param name="version">The version value.</param>
    /// <param name="fixture">Whether to inspect the fixed self-test files.</param>
    /// <returns>The verified files for subsequent signature operations.</returns>
    private static (string Vsix, string Zip) ValidatePackages(string directory, string version, bool fixture = false)
    {
        var vsix = PluginReleaseWorkspace.FindPackage(directory, fixture ? FixtureVsix : $"rpf-xaml-designer-{version}.vsix");
        var zip = PluginReleaseWorkspace.FindPackage(directory, fixture ? FixtureZip : $"rpf-rider-{version}.zip");
        ValidatePackage(vsix, version);
        ValidatePackage(zip, version);
        return (vsix, zip);
    }

    /// <summary>Checks a package host, documentation, version, and branding.</summary>
    /// <param name="path">The package file path.</param>
    /// <param name="version">The expected release version.</param>
    private static void ValidatePackage(string path, string version)
    {
        PluginReleaseWorkspace.RejectLink(path);
        using var archive = ZipFile.OpenRead(path);
        var entries = new List<string>();
        string? prefix = null;
        foreach (var entry in archive.Entries)
        {
            if (entry.FullName.EndsWith('/'))
            {
                continue;
            }

            entries.Add(entry.FullName);
            if (!entry.FullName.EndsWith("/host/RPF.Designer.Host.dll", StringComparison.Ordinal))
            {
                continue;
            }

            if (prefix is not null)
            {
                throw new InvalidDataException("Multiple designer host roots found.");
            }

            prefix = entry.FullName[..^HostAssembly.Length];
        }

        var hostPrefix = prefix ?? throw new InvalidDataException("Designer host root is missing.");
        var hostFiles = new List<string>();
        foreach (var entry in entries)
        {
            if (entry.StartsWith(hostPrefix, StringComparison.Ordinal))
            {
                hostFiles.Add(entry[hostPrefix.Length..]);
            }
        }

        ValidateHost(hostFiles.ToArray());
        ValidateDocuments(archive, hostPrefix[..^"host/".Length]);
        if (path.EndsWith(".vsix", StringComparison.Ordinal))
        {
            ValidateVsix(archive, version);
        }
        else
        {
            ValidateRider(archive, version);
        }
    }
}
