// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Rejects unsupported operations or release version characters.</summary>
    /// <param name="arguments">The release command arguments.</param>
    private static void ValidateArguments(string[] arguments)
    {
        if (arguments.Length != 3 || arguments[0] is not (BuildOperation or "inspect" or "sign" or "verify" or "self-test"))
        {
            throw new ArgumentException("Usage: PluginRelease.cs build|inspect|sign|verify|self-test directory release-version");
        }

        var expectedDirectory = arguments[0] == "self-test" ? "artifacts/plugin-signing-fixture" : "artifacts/plugins";
        if (!string.Equals(arguments[1].Replace('\\', '/'), expectedDirectory, StringComparison.Ordinal))
        {
            throw new ArgumentException("Use the fixed artifacts workspace for this operation.");
        }

        var version = arguments[2];
        _ = Version.Parse(version.Split('-')[0]);
        if (!Array.Exists(version.ToCharArray(), static c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '-')))
        {
            return;
        }

        throw new ArgumentException("Invalid release version.");
    }
}
