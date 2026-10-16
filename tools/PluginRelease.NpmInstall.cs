// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for NpmInstall.</summary>
    /// <returns>A task completing with the release result.</returns>
    private static Task NpmInstall()
    {
        if (!OperatingSystem.IsWindows())
        {
            return Run("npm", ["ci"], VsCode);
        }

        foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator))
        {
            var candidate = Path.Combine(directory.Trim('"'), "node_modules", "npm", "bin", "npm-cli.js");
            if (File.Exists(candidate))
            {
                return Run(NodeExecutable, [candidate, "ci"], VsCode);
            }
        }

        throw new FileNotFoundException("Cannot locate npm-cli.js beside a PATH entry. Install Node.js with npm.");
    }
}
