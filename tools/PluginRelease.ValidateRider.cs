// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.Xml.Linq;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for ValidateRider.</summary>
    /// <param name="archive">The archive value.</param>
    /// <param name="version">The version value.</param>
    private static void ValidateRider(ZipArchive archive, string version)
    {
        var found = false;
        foreach (var jar in archive.Entries)
        {
            if (!jar.FullName.EndsWith(".jar", StringComparison.Ordinal))
            {
                continue;
            }

            using var buffer = new MemoryStream();
            using (var stream = jar.Open())
            {
                stream.CopyTo(buffer);
            }

            buffer.Position = 0;
            using var nested = new ZipArchive(buffer);
            if (nested.GetEntry("META-INF/plugin.xml") is not { } descriptor)
            {
                continue;
            }

            using var descriptorStream = descriptor.Open();
            if (XDocument.Load(descriptorStream).Root?.Element(nameof(version))?.Value != version)
            {
                throw new InvalidDataException("Rider release version mismatch.");
            }

            CheckIcon(Entry(nested, "META-INF/pluginIcon.svg"), BrandingSvg);
            CheckIcon(Entry(nested, "META-INF/pluginIcon_dark.svg"), BrandingSvg);
            CheckIcon(Entry(nested, "icons/rpf.svg"), "rpf-icon-32.svg");
            found = true;
        }

        if (found)
        {
            return;
        }

        throw new InvalidDataException("Rider plugin descriptor is missing.");
    }
}
