// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for RequireRejection.</summary>
    /// <param name="directory">The directory value.</param>
    /// <param name="version">The version value.</param>
    /// <param name="jar">The jar value.</param>
    /// <param name="scenario">The scenario value.</param>
    /// <returns>A task completing with the release result.</returns>
    private static async Task RequireRejection(string directory, string version, string jar, string scenario)
    {
        try
        {
            await Verify(directory, version, jar);
        }
        catch (Exception error) when (error is InvalidDataException or InvalidOperationException)
        {
            await Console.Out.WriteLineAsync($"Correctly rejected {scenario}.");
            return;
        }

        throw new InvalidDataException($"Signing runtime incorrectly accepted {scenario}.");
    }
}
