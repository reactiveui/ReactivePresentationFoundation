// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for RequireNative.</summary>
    /// <param name="files">The files value.</param>
    /// <param name="runtime">The runtime value.</param>
    /// <param name="library">The library value.</param>
    private static void RequireNative(string[] files, string runtime, string library)
    {
        foreach (var path in files)
        {
            if (path.StartsWith($"runtimes/{runtime}/native/", StringComparison.Ordinal) && path.Contains(library, StringComparison.Ordinal))
            {
                return;
            }
        }

        throw new InvalidDataException($"Designer host is missing {library} native payload for {runtime}.");
    }
}
