// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Locates the JVM used to build the Rider plugin.</summary>
    /// <returns>The Gradle Java executable.</returns>
    private static string BuildJava()
    {
        var home = Environment.GetEnvironmentVariable("RPF_GRADLE_JAVA_HOME")
            ?? Environment.GetEnvironmentVariable("JAVA_HOME_21_X64");
        if (string.IsNullOrWhiteSpace(home))
        {
            return "java";
        }

        var executable = Path.Combine(home, "bin", OperatingSystem.IsWindows() ? "java.exe" : "java");
        return File.Exists(executable) ? executable : throw new FileNotFoundException("The configured Gradle JDK does not contain Java.", executable);
    }
}
