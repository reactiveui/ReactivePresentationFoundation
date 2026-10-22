// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Signs verified packages with the Certum hardware identity.</summary>
    /// <param name="directory">The directory value.</param>
    /// <param name="version">The version value.</param>
    /// <returns>A task completing with the release result.</returns>
    private static async Task Sign(string directory, string version)
    {
        var unsigned = Path.Combine(directory, "unsigned");
        ValidatePackages(unsigned, version);
        _ = Required("CERTUM_USER_ID");
        _ = Required("CERTUM_OTP_URI");
        _ = Required(CertificateFingerprint);
        var signed = Path.Combine(directory, "signed");
        if (Directory.Exists(signed))
        {
            throw new IOException("Signed output already exists; use a fresh release directory.");
        }

        var session = Directory.CreateTempSubdirectory("rpf-plugin-sign-");
        try
        {
            var staging = Path.Combine(session.FullName, "verified");
            _ = Directory.CreateDirectory(staging);
            var vsix = $"rpf-xaml-designer-{version}.vsix";
            var zip = $"rpf-rider-{version}.zip";
            File.Copy(Path.Combine(unsigned, vsix), Path.Combine(staging, vsix));
            var manifest = Path.Combine(staging, $"{vsix}.manifest");
            await Vsce([GenerateManifest, PackagePathOption, Path.Combine(staging, vsix), OutputOption, manifest]);
            var certificate = Path.Combine(staging, AuthorCertificate);
            await SignatureAdapter(["sign-cms", manifest, Path.Combine(staging, $"{vsix}.p7s"), certificate]);
            await SignatureAdapter(["sign-zip", Path.Combine(unsigned, zip), Path.Combine(staging, zip), certificate]);
            await Verify(staging, version);
            _ = Directory.CreateDirectory(signed);
            foreach (var file in Directory.GetFiles(staging))
            {
                File.Copy(file, Path.Combine(signed, Path.GetFileName(file)));
            }
        }
        finally
        {
            session.Delete(recursive: true);
        }
    }
}
