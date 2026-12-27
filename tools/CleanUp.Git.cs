// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Locates the system Git installation used by the repository cleaner.</summary>
internal static partial class CleanUp
{
    /// <summary>Finds Git without searching PATH or the repository.</summary>
    /// <returns>An absolute executable path.</returns>
    private static string GitExecutable()
    {
        string[] candidates = OperatingSystem.IsWindows()
            ? [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git", "cmd", "git.exe")]
            : ["/usr/bin/git", "/usr/local/bin/git", "/opt/homebrew/bin/git"];
        for (var i = 0; i < candidates.Length; i++)
        {
            if (Path.IsPathFullyQualified(candidates[i]) && File.Exists(candidates[i]))
            {
                return candidates[i];
            }
        }

        throw new InvalidOperationException("Git must be installed in a standard installation directory.");
    }
}
