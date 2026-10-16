// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Makes configured compiler JDKs discoverable while Gradle runs on Java 21.</summary>
    /// <param name="arguments">The Gradle command arguments.</param>
    /// <param name="localRider">An optional installed Rider distribution.</param>
    private static void AddGradleToolchains(List<string> arguments, string? localRider)
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in new[] { "RPF_BUILD_JAVA_HOME", "JAVA_HOME_25_X64", "JAVA_HOME", "RPF_SIGNING_JAVA_HOME", "JAVA_HOME_21_X64" })
        {
            AddJavaHome(paths, Environment.GetEnvironmentVariable(name));
        }

        if (!string.IsNullOrWhiteSpace(localRider))
        {
            AddJavaHome(paths, Path.Combine(localRider, "jbr"));
        }

        if (paths.Count == 0)
        {
            return;
        }

        arguments.Add($"-Dorg.gradle.java.installations.paths={string.Join(',', paths)}");
    }

    /// <summary>Adds an existing JDK without executing or modifying it.</summary>
    /// <param name="paths">The discovered compiler homes.</param>
    /// <param name="home">An optional configured JDK directory.</param>
    private static void AddJavaHome(HashSet<string> paths, string? home)
    {
        if (string.IsNullOrWhiteSpace(home) || !File.Exists(Path.Combine(home, "bin", OperatingSystem.IsWindows() ? "java.exe" : "java")))
        {
            return;
        }

        _ = paths.Add(Path.GetFullPath(home));
    }
}
