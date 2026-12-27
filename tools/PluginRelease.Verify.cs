// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Verifies package content and author provenance.</summary>
    /// <param name="directory">The directory value.</param>
    /// <param name="version">The version value.</param>
    /// <param name="fixture">Whether to verify the self-test files.</param>
    /// <returns>A task completing with the release result.</returns>
    private static async Task Verify(string directory, string version, bool fixture = false)
    {
        var (vsix, zip) = ValidatePackages(directory, version, fixture);
        var certificate = Path.Combine(directory, AuthorCertificate);
        PluginReleaseWorkspace.RejectLink(certificate);
        PluginReleaseWorkspace.RejectLink($"{vsix}.manifest");
        PluginReleaseWorkspace.RejectLink($"{vsix}.p7s");
        await SignatureAdapter(["verify-cms", $"{vsix}.manifest", $"{vsix}.p7s", certificate]);
        await SignatureAdapter(["verify-zip", zip, certificate]);

        // Regenerate the official content manifest to bind the CMS author signature to every VSIX byte.
        var regenerated = Path.Combine(Path.GetTempPath(), $"rpf-vsix-manifest-{Guid.NewGuid():N}");
        try
        {
            await Vsce([GenerateManifest, PackagePathOption, vsix, OutputOption, regenerated]);
            var actual = await File.ReadAllBytesAsync(regenerated);
            var expected = await File.ReadAllBytesAsync($"{vsix}.manifest");
            if (!CryptographicOperations.FixedTimeEquals(actual, expected))
            {
                throw new InvalidDataException("VSIX content does not match its signed VSCE manifest.");
            }
        }
        finally
        {
            File.Delete(regenerated);
        }

        await Console.Out.WriteLineAsync("VSIX Certum author provenance verified. Microsoft Marketplace trust is not asserted.");
        if (Environment.GetEnvironmentVariable("RPF_REQUIRE_VSCODE_MARKETPLACE_SIGNATURE") != "1")
        {
            return;
        }

        // A Certum author signature is not a Microsoft Marketplace service signature.
        await Vsce(["verify-signature", PackagePathOption, vsix, "--manifestPath", $"{vsix}.manifest", "--signaturePath", $"{vsix}.p7s"]);
    }
}
