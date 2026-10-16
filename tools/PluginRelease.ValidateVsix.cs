// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.Text.Json.Nodes;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for ValidateVsix.</summary>
    /// <param name="archive">The archive value.</param>
    /// <param name="version">The version value.</param>
    private static void ValidateVsix(ZipArchive archive, string version)
    {
        using var reader = new StreamReader(Entry(archive, "extension/package.json").Open());
        var manifest = JsonNode.Parse(reader.ReadToEnd()) ?? throw new InvalidDataException("VS Code manifest is missing.");
        if (manifest[nameof(version)]?.GetValue<string>() != version.Split('-')[0])
        {
            throw new InvalidDataException("VS Code release version mismatch.");
        }

        CheckIcon(Entry(archive, "extension/media/icon.png"), "rpf-icon.png");
    }
}
