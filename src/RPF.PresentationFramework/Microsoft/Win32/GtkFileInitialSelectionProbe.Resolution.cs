// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Resolves file startup hints against the captured process directory.</summary>
internal sealed partial class GtkFileInitialSelectionProbe
{
    /// <summary>Starts preparation with a cancellation-aware persistent-state reader.</summary>
    /// <param name="initial">The initial directory.</param>
    /// <param name="fallback">The default directory.</param>
    /// <param name="client">The optional client identity.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <param name="name">The initial file name.</param>
    /// <param name="operations">Optional filesystem and cancellation-aware history operations.</param>
    /// <param name="currentDirectoryError">A captured process-directory failure.</param>
    /// <returns>The started probe.</returns>
    internal static GtkFileInitialSelectionProbe CreateWithCancellation(
        string initial,
        string fallback,
        Guid? client,
        string currentDirectory,
        string name,
        GtkFileInitialSelectionOperations? operations = null,
        ExceptionDispatchInfo? currentDirectoryError = null) =>
        new(initial, fallback, client, currentDirectory, name, operations, currentDirectoryError);

    /// <summary>Resolves only a visited directory hint without truncating its contents.</summary>
    /// <param name="path">The directory hint.</param>
    /// <returns>The usable directory, or null.</returns>
    private string? Resolve(string? path)
    {
        if (IsClosed() || string.IsNullOrEmpty(path))
        {
            return null;
        }

        GtkFileSystemPath.Validate(path);
        if (!Path.IsPathFullyQualified(path))
        {
            _currentDirectoryError?.Throw();
        }

        try
        {
            var anchored = Path.IsPathFullyQualified(path) ? path : Path.Combine(_currentDirectory, path);
            return IsClosed() ? null : _resolveDirectory(anchored);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>Prepares a nonempty file name using the selected folder or captured process directory.</summary>
    /// <param name="name">The complete file name.</param>
    /// <param name="selected">The selected directory hint.</param>
    /// <returns>The resolved file-name path, or null.</returns>
    private string? ResolveName(string name, string selected)
    {
        if (IsClosed() || name.Length == 0)
        {
            return null;
        }

        GtkFileSystemPath.Validate(name);
        var exists = _directoryExists(selected);
        if (IsClosed())
        {
            return null;
        }

        var folder = exists ? selected : CurrentDirectory();
        return IsClosed() ? null : _resolveEntry(name, folder, IsClosed);
    }

    /// <summary>Delivers a capture failure only when the file name needs the process-directory argument.</summary>
    /// <returns>The captured process directory.</returns>
    private string CurrentDirectory()
    {
        _currentDirectoryError?.Throw();
        return _currentDirectory;
    }

    /// <summary>Resolves a directory with cancellation between native filesystem operations.</summary>
    /// <param name="path">The anchored path.</param>
    /// <returns>The existing directory, or null.</returns>
    private string? ResolveDirectory(string path) => UnixFileSystemPath.ResolveDirectoryHintCancellable(path, IsClosed);
}
