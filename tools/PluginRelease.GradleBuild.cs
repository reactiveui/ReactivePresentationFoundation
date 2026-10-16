// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Packages the Rider plugin using the supported build JDK.</summary>
    /// <param name="host">The shared designer host.</param>
    /// <param name="version">The planned plugin version.</param>
    /// <returns>A task completing after Gradle exits.</returns>
    private static Task GradleBuild(string host, string version)
    {
        var arguments = new List<string>
        {
            "-classpath", Path.Combine(Rider, "gradle/wrapper/gradle-wrapper.jar"), "org.gradle.wrapper.GradleWrapperMain",
            "buildPlugin", $"-PpluginVersion={version}", $"-PhostDir={host}", "--no-daemon", "--max-workers=2",
        };
        var localRider = Environment.GetEnvironmentVariable("RPF_RIDER_HOME");
        if (!string.IsNullOrWhiteSpace(localRider))
        {
            if (!File.Exists(Path.Combine(localRider, "product-info.json")))
            {
                throw new DirectoryNotFoundException("RPF_RIDER_HOME must identify an installed Rider distribution.");
            }

            arguments.Add($"-PriderLocalPath={Path.GetFullPath(localRider)}");
        }

        AddGradleToolchains(arguments, localRider);
        return Run(SigningJava(), arguments, Rider);
    }
}
