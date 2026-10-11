// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>The desktop runtime folders retained in universal IDE distributions.</summary>
    private static readonly HashSet<string> DesignerRuntimes =
        ["win-x64", "win-arm64", "linux-x64", "linux-arm64", "linux-musl-x64", "osx"];

    /// <summary>Removes debug symbols and unsupported architectures from the newly published host.</summary>
    /// <param name="host">The fresh host output directory.</param>
    private static void PruneHost(string host)
    {
        var root = Path.GetFullPath(host);
        var runtimes = Path.Combine(root, "runtimes");
        if (Directory.Exists(runtimes))
        {
            foreach (var directory in Directory.GetDirectories(runtimes))
            {
                if (DesignerRuntimes.Contains(Path.GetFileName(directory)))
                {
                    continue;
                }

                RequireOwnedOutput(directory, root);
                Directory.Delete(directory, recursive: true);
            }
        }

        foreach (var file in Directory.GetFiles(root, "*.pdb", SearchOption.AllDirectories))
        {
            RequireOwnedOutput(file, root);
            File.Delete(file);
        }
    }

    /// <summary>Rejects cleanup targets outside the new host or crossing linked directories.</summary>
    /// <param name="path">The generated cleanup target.</param>
    /// <param name="root">The absolute fresh host directory.</param>
    private static void RequireOwnedOutput(string path, string root)
    {
        var resolved = Path.GetFullPath(path);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!resolved.StartsWith($"{root}{Path.DirectorySeparatorChar}", comparison))
        {
            throw new InvalidDataException("Designer cleanup target is outside its fresh host output.");
        }

        for (var current = resolved; !string.Equals(current, root, comparison); current = Path.GetDirectoryName(current)!)
        {
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException("Designer cleanup cannot cross a linked directory.");
            }
        }
    }
}
