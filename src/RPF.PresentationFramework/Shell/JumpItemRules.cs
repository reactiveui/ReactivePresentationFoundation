// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/JumpList.cs.
using System.IO;

namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Decides which jump items a jump list accepts and which of two items stand for the same entry.</summary>
internal static class JumpItemRules
{
    /// <summary>The longest icon path a shortcut can hold, which the operating system limits to the maximum path length.</summary>
    private const int MaximumIconPathLength = 260;

    /// <summary>The icon index that asks for no icon.</summary>
    private const int NoIconIndex = -1;

    /// <summary>Checks that the platform can show an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when the item is a path that exists or a task that has what it needs.</returns>
    internal static bool IsValid(JumpItem item) => item switch
    {
        JumpPath path => IsValidPath(path),
        JumpTask task => IsValidTask(task, true),
        _ => false,
    };

    /// <summary>Checks a task. A task needs a title; one without a title is a separator, which only the tasks category can hold.</summary>
    /// <param name="task">The task.</param>
    /// <param name="allowSeparators">Whether a task without a title is a separator rather than an invalid item.</param>
    /// <returns>Whether the task is valid.</returns>
    internal static bool IsValidTask(JumpTask task, bool allowSeparators)
    {
        if (string.IsNullOrEmpty(task.Title) && (!allowSeparators || !string.IsNullOrEmpty(task.CustomCategory)))
        {
            return false;
        }

        // The icon location is limited to the maximum path length; a longer one would corrupt the saved shortcut.
        return task.IconResourceIndex == NoIconIndex || string.IsNullOrEmpty(task.IconResourcePath) || task.IconResourcePath.Length < MaximumIconPathLength;
    }

    /// <summary>Gets the program a task starts: the path it names, or the running program when it names none.</summary>
    /// <param name="task">The task.</param>
    /// <returns>The path of the program.</returns>
    internal static string ApplicationPathOf(JumpTask task) => string.IsNullOrEmpty(task.ApplicationPath) ? Environment.ProcessPath ?? string.Empty : task.ApplicationPath;

    /// <summary>Checks whether two items are the same entry of a list, as the shell compares them.</summary>
    /// <param name="candidate">The item that the application wants to add.</param>
    /// <param name="listed">An item of the list that the user removed.</param>
    /// <returns>True when both are the same file or folder, or the same task.</returns>
    internal static bool IsSameEntry(JumpItem candidate, JumpItem listed)
    {
        // A shell shortcut has no comparison of its own: the shell concatenates the upper-cased path and title with the arguments as written.
        return candidate switch
        {
            JumpPath candidatePath => listed is JumpPath listedPath && IsSamePath(candidatePath.Path, listedPath.Path),
            JumpTask candidateTask => listed is JumpTask listedTask && string.Equals(Identify(candidateTask), Identify(listedTask), StringComparison.Ordinal),
            _ => false,
        };
    }

    /// <summary>Checks a path item: it needs a path that names a file or a folder that exists.</summary>
    /// <param name="path">The item.</param>
    /// <returns>Whether the item is valid.</returns>
    private static bool IsValidPath(JumpPath path)
    {
        try
        {
            if (string.IsNullOrEmpty(path.Path))
            {
                return false;
            }

            var full = Path.GetFullPath(path.Path);
            return File.Exists(full) || Directory.Exists(full);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or IOException or UnauthorizedAccessException)
        {
            // A path the operating system cannot resolve is an item it would reject.
            return false;
        }
    }

    /// <summary>Compares two paths the way the file system of the platform does.</summary>
    /// <param name="first">The first path.</param>
    /// <param name="second">The second path.</param>
    /// <returns>Whether both name the same entry.</returns>
    private static bool IsSamePath(string first, string second)
    {
        if (string.IsNullOrEmpty(first) || string.IsNullOrEmpty(second))
        {
            return false;
        }

        try
        {
            var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            return string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)), comparison);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    /// <summary>Builds the text the shell compares tasks by: path and title without case, then the arguments exactly.</summary>
    /// <param name="task">The task.</param>
    /// <returns>The text.</returns>
    private static string Identify(JumpTask task) => ApplicationPathOf(task).ToUpperInvariant() + (task.Title ?? string.Empty).ToUpperInvariant() + (task.Arguments ?? string.Empty);
}

#nullable restore annotations
