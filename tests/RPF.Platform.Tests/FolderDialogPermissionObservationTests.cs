// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Characterizes folder acceptance when Unix directory access is denied.</summary>
public sealed class FolderDialogPermissionObservationTests
{
    /// <summary>Existence alone can accept a directory that cannot be enumerated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingInaccessibleDirectoryIsCurrentlyAccepted()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Requires Unix directory permissions.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-permission-");
        var child = Directory.CreateDirectory(Path.Combine(root.FullName, "denied"));
        try
        {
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
            var state = new FolderDialogNameState(string.Empty, root.FullName);
            state.EntryChanged(child.Name);
            await Assert.That(state.TryResolve(root.FullName, [], out var names)).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(child.FullName);
        }
        finally
        {
            File.SetUnixFileMode(child.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            root.Delete(recursive: true);
        }
    }
}
