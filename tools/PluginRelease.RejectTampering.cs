// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for RejectTampering.</summary>
    /// <param name="directory">The directory value.</param>
    /// <param name="version">The version value.</param>
    /// <param name="jar">The jar value.</param>
    /// <param name="vsix">The vsix value.</param>
    /// <param name="signedZip">The signedZip value.</param>
    /// <returns>A task completing with the release result.</returns>
    private static async Task RejectTampering(string directory, string version, string jar, string vsix, string signedZip)
    {
        var originalVsix = await File.ReadAllBytesAsync(vsix);
        var originalZip = await File.ReadAllBytesAsync(signedZip);
        await using (var archive = await ZipFile.OpenAsync(vsix, ZipArchiveMode.Update))
        {
            WriteEntry(archive, "extension/tampered.txt", "tampered");
        }

        await RequireRejection(directory, version, jar, "tampered VSIX");
        await File.WriteAllBytesAsync(vsix, originalVsix);
        await using (var archive = await ZipFile.OpenAsync(signedZip, ZipArchiveMode.Update))
        {
            WriteEntry(archive, "rpf/tampered.txt", "tampered");
        }

        await RequireRejection(directory, version, jar, "tampered Rider ZIP");
        await File.WriteAllBytesAsync(signedZip, originalZip);
        var cms = await File.ReadAllBytesAsync($"{vsix}.p7s");
        cms[^1] ^= 1;
        await File.WriteAllBytesAsync($"{vsix}.p7s", cms);
        await RequireRejection(directory, version, jar, "tampered CMS signature");
    }
}
