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
    /// <param name="jar">The jar value.</param>
    /// <returns>A task completing with the release result.</returns>
    private static async Task Sign(string directory, string version, string jar)
    {
        var unsigned = Path.Combine(directory, "unsigned");
        ValidatePackages(unsigned, version);
        _ = Required("CERTUM_EMAIL");
        _ = Required("CERTUM_OTP");
        _ = Required(CertificateFingerprint);
        var module = Required("SSIGN_MODULE");
        if (!OperatingSystem.IsLinux() || !File.Exists(module) || module.Contains('\n', StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Signing requires Linux and the installed Certum PKCS11 module.");
        }

        var signed = Path.Combine(directory, "signed");
        if (Directory.Exists(signed))
        {
            throw new IOException("Signed output already exists; use a fresh release directory.");
        }

        var session = Path.Combine(Path.GetFullPath(Required("RUNNER_TEMP")), $"rpf-plugin-sign-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(session, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var previousRuntime = Environment.GetEnvironmentVariable(RuntimeDirectory);
        try
        {
            Environment.SetEnvironmentVariable(RuntimeDirectory, session);
            var configuration = Path.Combine(session, "pkcs11.cfg");
            await File.WriteAllTextAsync(configuration, $"name = RpfPlugins\nlibrary = {module}\nslotListIndex = 0\n");
            File.SetUnixFileMode(configuration, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            var staging = Path.Combine(session, "verified");
            _ = Directory.CreateDirectory(staging);
            var vsix = $"rpf-xaml-designer-{version}.vsix";
            var zip = $"rpf-rider-{version}.zip";
            File.Copy(Path.Combine(unsigned, vsix), Path.Combine(staging, vsix));
            var manifest = Path.Combine(staging, $"{vsix}.manifest");
            await Vsce([GenerateManifest, PackagePathOption, Path.Combine(staging, vsix), OutputOption, manifest]);
            var certificate = Path.Combine(staging, AuthorCertificate);
            await Java(jar, ["sign-cms", manifest, Path.Combine(staging, $"{vsix}.p7s"), configuration, certificate]);
            await Java(jar, ["sign-zip", Path.Combine(unsigned, zip), Path.Combine(staging, zip), configuration, certificate]);
            await Verify(staging, version, jar);
            _ = Directory.CreateDirectory(signed);
            foreach (var file in Directory.GetFiles(staging))
            {
                File.Copy(file, Path.Combine(signed, Path.GetFileName(file)));
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(RuntimeDirectory, previousRuntime);
            Directory.Delete(session, recursive: true);
        }
    }
}
