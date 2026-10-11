// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Characterizes folder acceptance when Unix directory access is denied.</summary>
public sealed class FolderDialogPermissionObservationTests
{
    /// <summary>Typed and native selections accept existing unreadable directories and links to them.</summary>
    /// <param name="symbolicLink">Whether the selected path is a symbolic link.</param>
    /// <param name="multiple">Whether an accessible folder precedes the inaccessible one.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ExistingInaccessibleDirectoryIsAccepted(bool symbolicLink, bool multiple)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Requires Unix directory permissions.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-permission-");
        var child = Directory.CreateDirectory(Path.Combine(root.FullName, "denied"));
        var readable = Directory.CreateDirectory(Path.Combine(root.FullName, "readable"));
        try
        {
            var selected = child.FullName;
            if (symbolicLink)
            {
                selected = Path.Combine(root.FullName, "link");
                _ = Directory.CreateSymbolicLink(selected, child.FullName);
            }

            File.SetUnixFileMode(child.FullName, UnixFileMode.None);
            try
            {
                _ = Directory.GetFileSystemEntries(child.FullName);
                Skip.Test("The current user can enumerate a mode-000 directory.");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                // Confirm that this process is actually subject to the directory permissions.
            }

            await Assert.That(Directory.Exists(child.FullName)).IsTrue();
            await Assert.That(() => Directory.GetFileSystemEntries(child.FullName)).Throws<UnauthorizedAccessException>();
            var state = new FolderDialogNameState(string.Empty, root.FullName, multiselect: multiple);
            var selectedName = Path.GetFileName(selected);
            state.EntryChanged(multiple ? $"\"{readable.Name}\" \"{selectedName}\"" : selectedName);
            var selection = multiple ? new[] { readable.FullName, selected } : [selected];
            await Assert.That(state.TryResolve(root.FullName, [], out var names)).IsTrue();
            await Assert.That(names.SequenceEqual(selection, StringComparer.Ordinal)).IsTrue();
            state.SelectionChanged(root.FullName, selection);
            await Assert.That(state.TryResolve(root.FullName, selection, out names)).IsTrue();
            await Assert.That(names.SequenceEqual(selection, StringComparer.Ordinal)).IsTrue();
        }
        finally
        {
            File.SetUnixFileMode(child.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            root.Delete(recursive: true);
        }
    }

    /// <summary>A target that becomes unreadable during link resolution remains selectable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetBecomingUnreadableDuringResolutionIsAccepted()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Requires Unix directory permissions.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-permission-race-");
        var child = Directory.CreateDirectory(Path.Combine(root.FullName, "denied"));
        const UnixFileMode permissions = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        const int completionTimeoutSeconds = 10;
        try
        {
            File.SetUnixFileMode(child.FullName, UnixFileMode.None);
            try
            {
                using var entries = Directory.EnumerateFileSystemEntries(child.FullName).GetEnumerator();
                Skip.Test("The current user can enumerate a mode-000 directory.");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                // Confirm that this process is subject to the directory permissions.
            }

            File.SetUnixFileMode(child.FullName, permissions);
            using var probe = new FolderDialogAcceptanceProbe(
                _ => (true, [child.FullName]),
                true,
                (_, _, _) => DenyPermissions(child.FullName));
            var valid = true;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), TimeSpan.FromSeconds(completionTimeoutSeconds))).IsTrue();
            await Assert.That(valid).IsTrue();
            await Assert.That(names.SequenceEqual([child.FullName], StringComparer.Ordinal)).IsTrue();
        }
        finally
        {
            File.SetUnixFileMode(child.FullName, permissions);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Revokes Unix permissions during a worker callback.</summary>
    /// <param name="path">The directory to change.</param>
    private static void DenyPermissions(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        File.SetUnixFileMode(path, UnixFileMode.None);
    }
}
