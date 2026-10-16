// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.Security.Cryptography;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>The source README filename.</summary>
    private const string ReadmeFileName = "README.md";

    /// <summary>The canonical repository licence filename.</summary>
    private const string LicenseFileName = "LICENSE";

    /// <summary>Checks package-local documentation against its canonical source.</summary>
    /// <param name="archive">The release archive.</param>
    /// <param name="prefix">The package root path.</param>
    private static void ValidateDocuments(ZipArchive archive, string prefix)
    {
        var vsix = prefix == "extension/";
        var plugin = vsix ? "RPF.VSCode" : "RPF.Rider";
        CheckDocument(archive, $"{prefix}{(vsix ? "readme.md" : ReadmeFileName)}", Path.Combine(Root, "Plugins", plugin, ReadmeFileName));
        CheckDocument(archive, $"{prefix}{(vsix ? "LICENSE.txt" : LicenseFileName)}", Path.Combine(Root, LicenseFileName));
    }

    /// <summary>Rejects a missing or changed package document.</summary>
    /// <param name="archive">The release archive.</param>
    /// <param name="path">The package document path.</param>
    /// <param name="canonical">The canonical source path.</param>
    private static void CheckDocument(ZipArchive archive, string path, string canonical)
    {
        using var packaged = Entry(archive, path).Open();
        using var source = File.OpenRead(canonical);
        if (CryptographicOperations.FixedTimeEquals(SHA256.HashData(packaged), SHA256.HashData(source)))
        {
            return;
        }

        throw new InvalidDataException($"Package documentation differs from {canonical}.");
    }

    /// <summary>Adds canonical documents to signing fixtures.</summary>
    /// <param name="archive">The fixture archive.</param>
    /// <param name="prefix">The package root path.</param>
    /// <param name="plugin">The plugin source directory name.</param>
    private static void AddDocuments(ZipArchive archive, string prefix, string plugin)
    {
        var vsix = plugin == "RPF.VSCode";
        _ = archive.CreateEntryFromFile(Path.Combine(Root, "Plugins", plugin, ReadmeFileName), $"{prefix}{(vsix ? "readme.md" : ReadmeFileName)}");
        _ = archive.CreateEntryFromFile(Path.Combine(Root, LicenseFileName), $"{prefix}{(vsix ? "LICENSE.txt" : LicenseFileName)}");
    }
}
