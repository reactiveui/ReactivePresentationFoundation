// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for Build.</summary>
    /// <param name="directory">The directory value.</param>
    /// <param name="version">The version value.</param>
    /// <returns>A task completing with the release result.</returns>
    private static async Task Build(string directory, string version)
    {
        var unsigned = Path.Combine(directory, "unsigned");
        if (Directory.Exists(directory) && Directory.GetFileSystemEntries(directory).Length != 0)
        {
            throw new IOException("Build output must be empty to prevent stale release packages.");
        }

        _ = Directory.CreateDirectory(unsigned);
        var host = Path.Combine(directory, "host");
        await Run(
            "dotnet",
            ["publish", "Plugins/RPF.Designer.Host/RPF.Designer.Host.csproj", "-c", "Release", "-o", host,
                $"-p:Version={version}", "-p:DebugType=None", "-p:DebugSymbols=false", "--nologo",
                "--disable-build-servers", "-m:2", "-p:UseSharedCompilation=false"],
            Root);
        PruneHost(host);
        var hostFiles = Directory.GetFiles(host, "*", SearchOption.AllDirectories);
        for (var index = 0; index < hostFiles.Length; index++)
        {
            hostFiles[index] = Path.GetRelativePath(host, hostFiles[index]).Replace('\\', '/');
        }

        ValidateHost(hostFiles);
        CopyBranding();
        File.Copy(Path.Combine(Root, "LICENSE"), Path.Combine(VsCode, "LICENSE"), overwrite: true);
        await NpmInstall();

        await PackageVsix(unsigned, version, host);

        await GradleBuild(host, version);
        var zip = Directory.GetFiles(Path.Combine(Rider, BuildOperation, "distributions"), $"*-{version}.zip");
        if (zip.Length != 1)
        {
            throw new InvalidDataException("Expected exactly one Rider distribution for the release version.");
        }

        File.Copy(zip[0], Path.Combine(unsigned, $"rpf-rider-{version}.zip"));
        _ = ValidatePackages(unsigned, version);
    }
}
