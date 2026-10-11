// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Packages the VS Code extension with the published host.</summary>
    /// <param name="unsigned">The package output directory.</param>
    /// <param name="version">The release version.</param>
    /// <param name="host">The published host directory.</param>
    /// <returns>A task completing after VSIX packaging.</returns>
    private static async Task PackageVsix(string unsigned, string version, string host)
    {
        // VS Code uses a numeric version with its separate prerelease flag; Rider preserves the complete release version.
        var numericVersion = version.Split('-')[0];
        Environment.SetEnvironmentVariable("RPF_DESIGNER_HOST_SOURCE", host);
        try
        {
            var command = new List<string>
            {
                "node_modules/@vscode/vsce/vsce", "package", numericVersion, "--no-git-tag-version",
                "--no-update-package-json", "--no-dependencies", "--no-rewrite-relative-links",
                OutputOption, Path.Combine(unsigned, $"rpf-xaml-designer-{version}.vsix")
            };
            if (version.Contains('-', StringComparison.Ordinal))
            {
                command.Add("--pre-release");
            }

            await Run(NodeExecutable, command, VsCode);
        }
        finally
        {
            Environment.SetEnvironmentVariable("RPF_DESIGNER_HOST_SOURCE", null);
        }
    }
}
