// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;

namespace OperationsDashboard;

/// <summary>Confines automation receipts to the working directory's receipts folder.</summary>
internal static class ReceiptPath
{
    /// <summary>Validates an optional receipt destination without accepting traversal or links.</summary>
    /// <param name="path">A file name or an absolute path directly inside the receipts folder.</param>
    /// <returns>The confined full path, or null when output is disabled.</returns>
    internal static string? Resolve(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var root = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "receipts"));
        var name = Path.GetFileName(path);
        ValidateName(path, name);

        var result = Path.GetFullPath(Path.Combine(root, name));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (Path.IsPathFullyQualified(path) && !string.Equals(Path.GetFullPath(path), result, comparison))
        {
            throw new ArgumentException("Receipt output must be inside the receipts folder.", nameof(path));
        }

        // Check every existing ancestor, including the working directory, for symbolic links or junctions.
        for (var directory = new DirectoryInfo(root); directory is not null; directory = directory.Parent)
        {
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0 && directory.Exists)
            {
                throw new IOException("Receipt output cannot traverse a symbolic link or junction.");
            }
        }

        _ = Directory.CreateDirectory(root);
        if (File.Exists(result) || Directory.Exists(result))
        {
            throw new IOException("Receipt output must name a new file.");
        }

        return result;
    }

    /// <summary>Rejects names that can select another directory or stream.</summary>
    /// <param name="path">The requested path.</param>
    /// <param name="name">The final file name.</param>
    private static void ValidateName(string path, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains(':') || name.Contains('\\') ||
            (!Path.IsPathFullyQualified(path) && !string.Equals(path, name, StringComparison.Ordinal)))
        {
            throw new ArgumentException("Receipt output must be a file name inside the receipts folder.", nameof(path));
        }
    }
}
