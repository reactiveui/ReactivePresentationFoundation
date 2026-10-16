// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.Security.Cryptography;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for CheckIcon.</summary>
    /// <param name="entry">The entry value.</param>
    /// <param name="canonical">The canonical value.</param>
    private static void CheckIcon(ZipArchiveEntry entry, string canonical)
    {
        using var stream = entry.Open();
        using var original = File.OpenRead(Path.Combine(Root, "assets", "branding", canonical));
        if (CryptographicOperations.FixedTimeEquals(SHA256.HashData(stream), SHA256.HashData(original)))
        {
            return;
        }

        throw new InvalidDataException("Plugin icon differs from canonical RPF branding.");
    }
}
