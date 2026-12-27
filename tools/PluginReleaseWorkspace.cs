// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Validates the workspace used by the IDE package and signing commands.</summary>
internal static class PluginReleaseWorkspace
{
    /// <summary>Resolves a release directory beneath the repository's artifacts directory.</summary>
    /// <param name="root">The repository directory.</param>
    /// <param name="path">The requested output or input directory.</param>
    /// <returns>The absolute path of the release workspace.</returns>
    internal static string Resolve(string root, string path)
    {
        var artifacts = Path.Combine(root, "artifacts");
        var directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path, root));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!directory.StartsWith(artifacts + Path.DirectorySeparatorChar, comparison))
        {
            throw new ArgumentException("Choose a release directory beneath artifacts.", nameof(path));
        }

        for (var current = directory; !string.Equals(current, root, comparison); current = Path.GetDirectoryName(current)!)
        {
            RejectLink(current);
        }

        RejectLink(Path.Combine(directory, "unsigned"));
        RejectLink(Path.Combine(directory, "signed"));
        return directory;
    }

    /// <summary>Resolves only a literal child already present in the verified package directory.</summary>
    /// <param name="directory">The package directory.</param>
    /// <param name="name">The expected package name, including the release version.</param>
    /// <returns>The matching regular file.</returns>
    internal static string FindPackage(string directory, string name)
    {
        RejectLink(directory);
        foreach (var entry in new DirectoryInfo(directory).EnumerateFiles())
        {
            if (string.Equals(entry.Name, name, StringComparison.Ordinal))
            {
                RejectLink(entry.FullName);
                return entry.FullName;
            }
        }

        throw new FileNotFoundException("The requested package is missing from the release directory.", name);
    }

    /// <summary>Rejects symlinks, including broken links and Windows junctions.</summary>
    /// <param name="path">An existing or prospective workspace component.</param>
    internal static void RejectLink(string path)
    {
        var entry = new FileInfo(path);
        if (entry.LinkTarget is not null || (entry.Attributes != (FileAttributes)(-1) && (entry.Attributes & FileAttributes.ReparsePoint) != 0))
        {
            throw new IOException("Release paths cannot cross symbolic links or reparse points.");
        }
    }
}
