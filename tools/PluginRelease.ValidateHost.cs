// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for ValidateHost.</summary>
    /// <param name="files">The files value.</param>
    private static void ValidateHost(string[] files)
    {
        const string RuntimePrefix = "runtimes/";
        foreach (var file in files)
        {
            if (file.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Designer distributions must exclude debug symbols.");
            }

            if (file.StartsWith(RuntimePrefix, StringComparison.Ordinal))
            {
                var end = file.IndexOf('/', RuntimePrefix.Length);
                if (end < 0 || !DesignerRuntimes.Contains(file[RuntimePrefix.Length..end]))
                {
                    throw new InvalidDataException("Designer distribution contains an unsupported runtime folder.");
                }
            }
        }

        foreach (var required in new[] { HostAssembly, "RPF.Designer.Host.runtimeconfig.json", "RPF.Designer.Host.deps.json", "RPF.Wpf.Skia.dll", "RPF.Xaml.Compiler.dll" })
        {
            if (Array.IndexOf(files, required) < 0)
            {
                throw new InvalidDataException($"Designer host is missing {required}.");
            }
        }

        foreach (var runtime in new[] { "win-x64", "win-arm64", "linux-x64", "linux-arm64", "osx" })
        {
            foreach (var library in new[] { "SkiaSharp", "HarfBuzzSharp" })
            {
                RequireNative(files, runtime, library);
            }
        }
    }
}
