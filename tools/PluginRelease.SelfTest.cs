// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Exercises both signature formats and tamper rejection.</summary>
    /// <param name="directory">The directory value.</param>
    /// <param name="version">The version value.</param>
    /// <param name="jar">The jar value.</param>
    /// <returns>A task completing with the release result.</returns>
    private static async Task SelfTest(string directory, string version, string jar)
    {
        if (Directory.Exists(directory))
        {
            throw new IOException("Self-test output must not already exist.");
        }

        _ = Directory.CreateDirectory(directory);
        var vsix = Path.Combine(directory, $"rpf-xaml-designer-{version}.vsix");
        var unsignedZip = Path.Combine(directory, "fixture-unsigned.zip");
        var signedZip = Path.Combine(directory, $"rpf-rider-{version}.zip");
        CreateFixtures(directory, version, vsix, unsignedZip);

        await Vsce([GenerateManifest, PackagePathOption, vsix, OutputOption, $"{vsix}.manifest"]);
        var certificatePath = Path.Combine(directory, AuthorCertificate);
        await Java(jar, ["self-test-sign", $"{vsix}.manifest", $"{vsix}.p7s", unsignedZip, signedZip, certificatePath]);
        using var certificate = X509Certificate2.CreateFromPem(await File.ReadAllTextAsync(certificatePath));
        var priorFingerprint = Environment.GetEnvironmentVariable(CertificateFingerprint);
        Environment.SetEnvironmentVariable(CertificateFingerprint, certificate.GetCertHashString(HashAlgorithmName.SHA256));
        try
        {
            await Verify(directory, version, jar);
            await RejectTampering(directory, version, jar, vsix, signedZip);
            await Console.Out.WriteLineAsync("Signing runtime self-check passed: both formats verify and reject tampering.");
        }
        finally
        {
            Environment.SetEnvironmentVariable(CertificateFingerprint, priorFingerprint);
        }
    }
}
