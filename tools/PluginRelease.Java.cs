// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for Java.</summary>
    /// <param name="jar">The jar value.</param>
    /// <param name="arguments">The arguments value.</param>
    /// <returns>A task completing with the release result.</returns>
    private static Task Java(string jar, IEnumerable<string> arguments) =>
        Run(SigningJava(), Prepend(["--class-path", jar, Path.Combine(Root, "Plugins", "Signing", "PluginSigner.java")], arguments), Root);

    /// <summary>Uses a dedicated JDK for the signing bridge independently of Gradle.</summary>
    /// <returns>The signing Java executable path.</returns>
    private static string SigningJava()
    {
        // ZIP Signer 0.1.43 bundles protobuf Unsafe APIs deprecated by JDK 24; use JDK 21 for this bridge.
        var home = Environment.GetEnvironmentVariable("RPF_SIGNING_JAVA_HOME")
            ?? Environment.GetEnvironmentVariable("JAVA_HOME_21_X64");
        if (string.IsNullOrWhiteSpace(home))
        {
            return "java";
        }

        var executable = Path.Combine(home, "bin", OperatingSystem.IsWindows() ? "java.exe" : "java");
        return File.Exists(executable) ? executable : throw new FileNotFoundException("The configured signing JDK does not contain Java.", executable);
    }
}
