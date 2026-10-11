// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Allows roughly thirty seconds for remote tree refreshes.</summary>
    private const int NetworkRefreshTimeoutTicks = 600;

    /// <summary>Exercises changes made through the backing path of a network mount.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedRootNetwork()
    {
        var mountParent = Environment.GetEnvironmentVariable("RPF_NETWORK_MOUNT_ROOT");
        var backingParent = Environment.GetEnvironmentVariable("RPF_NETWORK_BACKING_ROOT");
        if (string.IsNullOrWhiteSpace(mountParent) || string.IsNullOrWhiteSpace(backingParent) ||
            !Directory.Exists(mountParent) || !Directory.Exists(backingParent) ||
            string.Equals(Path.GetFullPath(mountParent), Path.GetFullPath(backingParent), StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Set RPF_NETWORK_MOUNT_ROOT and RPF_NETWORK_BACKING_ROOT to distinct existing paths to the same network-backed directory.");
        }

        mountParent = Path.GetFullPath(mountParent);
        backingParent = Path.GetFullPath(backingParent);
        var name = $"rpf-network-tree-{Guid.NewGuid():N}";
        var backingRoot = Path.Combine(backingParent, name);
        var mountRoot = Path.Combine(mountParent, name);
        _ = Directory.CreateDirectory(backingRoot);
        try
        {
            _ = Directory.CreateDirectory(Path.Combine(backingRoot, "m-kept"));
            var marker = $".rpf-marker-{Guid.NewGuid():N}";
            _ = Directory.CreateDirectory(Path.Combine(backingRoot, marker));
            if (!Directory.Exists(Path.Combine(mountRoot, marker)))
            {
                throw new InvalidOperationException("The mount and backing paths do not expose the same fixture.");
            }

            Directory.Delete(Path.Combine(backingRoot, marker));
            var observed = ExerciseRootNetwork(mountRoot, backingRoot);
            await Assert.That(observed.InitiallyLoaded).IsTrue();
            await Assert.That(observed.Created).IsTrue();
            await Assert.That(observed.Deleted).IsTrue();
            await Assert.That(observed.Result).IsFalse();
        }
        finally
        {
            Directory.Delete(backingRoot, recursive: true);
        }
    }

    /// <summary>Reads the production tree while changing its directory through the backing path.</summary>
    /// <param name="mountRoot">The root presented to the dialog.</param>
    /// <param name="backingRoot">The matching direct backing directory.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool InitiallyLoaded, bool Created, bool Deleted) ExerciseRootNetwork(string mountRoot, string backingRoot)
    {
        const int waitingForCreate = 1;
        const int waitingForDelete = 2;
        const int completed = 3;
        var kept = Path.Combine(mountRoot, "m-kept");
        var created = Path.Combine(mountRoot, "a-created");
        var backingCreated = Path.Combine(backingRoot, "a-created");
        var dialog = new OpenFolderDialog { RootDirectory = mountRoot, InitialDirectory = mountRoot, AddToRecent = false };
        var stage = 0;
        var initial = false;
        var sawCreated = false;
        var sawDeleted = false;
        var result = Drive(
            () => dialog.ShowDialog(),
            (window, message, tick) =>
            {
                if (tick >= NetworkRefreshTimeoutTicks)
                {
                    throw new InvalidOperationException($"Network root tree refresh stalled at stage {stage}.");
                }

                var tree = FindRefreshTree(window, message, tick);
                if (tree == 0)
                {
                    return;
                }

                if (stage == 0)
                {
                    var path = NativeMethods.TreePath("0");
                    try
                    {
                        _ = NativeMethods.ExpandTreeRow(tree, path, 0);
                    }
                    finally
                    {
                        NativeMethods.FreeTreePath(path);
                    }

                    if (IsExpanded(tree, "0") && TreeRowFolder(tree, "0:0") == kept && TreeRowFolder(tree, "0:1") is null)
                    {
                        initial = true;
                        _ = Directory.CreateDirectory(backingCreated);
                        stage = waitingForCreate;
                    }
                }
                else if (stage == waitingForCreate && TreeRowFolder(tree, "0:0") == created && TreeRowFolder(tree, "0:1") == kept && TreeRowFolder(tree, "0:2") is null)
                {
                    sawCreated = true;
                    Directory.Delete(backingCreated);
                    stage = waitingForDelete;
                }
                else if (stage == waitingForDelete && TreeRowFolder(tree, "0:0") == kept && TreeRowFolder(tree, "0:1") is null)
                {
                    sawDeleted = true;
                    stage = completed;
                    NativeMethods.Respond(window, Cancel);
                }
            },
            NetworkRefreshTimeoutTicks);
        return (result, initial, sawCreated, sawDeleted);
    }
}
