// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for Signer.</summary>
    /// <returns>A task completing with the release result.</returns>
    private static async Task<string> Signer()
    {
        var directory = Path.GetFullPath(Environment.GetEnvironmentVariable("RUNNER_TEMP") ?? Path.GetTempPath());
        var path = Path.Combine(directory, "rpf-marketplace-zip-signer-0.1.43.jar");
        if (!File.Exists(path))
        {
            var content = await Client.GetByteArrayAsync(new Uri("https://repo.maven.apache.org/maven2/org/jetbrains/marketplace-zip-signer/0.1.43/marketplace-zip-signer-0.1.43-all.jar"));
            await File.WriteAllBytesAsync(path, content);
        }

        await using var file = File.OpenRead(path);
        var checksum = await SHA256.HashDataAsync(file);
        if (!CryptographicOperations.FixedTimeEquals(checksum, Convert.FromHexString(SignerHash)))
        {
            throw new InvalidDataException("ZIP Signer checksum mismatch.");
        }

        return path;
    }
}
