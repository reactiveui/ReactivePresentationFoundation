// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The number of initially present numbered folders.</summary>
    private const int BulkInitialCount = 64;

    /// <summary>The number of initial folders removed during the update.</summary>
    private const int BulkRemovedCount = 8;

    /// <summary>The gap between initial numbered folders.</summary>
    private const int BulkStride = 2;

    /// <summary>The completed scenario stage.</summary>
    private const int BulkCompletedStage = 2;

    /// <summary>The number of numbered folders after the update.</summary>
    private const int BulkFinalCount = (BulkInitialCount * BulkStride) - BulkRemovedCount;

    /// <summary>Exercises interleaved additions and removals while a sibling subtree remains selected.</summary>
    /// <param name="parent">The owned temporary parent directory.</param>
    /// <returns>The dialog result and ordered-row observation.</returns>
    private static (bool? Result, bool Ordered, bool Preserved) ExerciseFolderRootTreeBulk(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "bulk-root")).FullName;
        for (var index = 0; index < BulkInitialCount; index++)
        {
            _ = Directory.CreateDirectory(BulkPath(root, index * BulkStride));
        }

        var kept = Directory.CreateDirectory(Path.Combine(root, "m-kept")).FullName;
        var selected = Directory.CreateDirectory(Path.Combine(kept, "nested")).FullName;
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = selected, AddToRecent = false };
        var stage = 0;
        var ordered = false;
        var preserved = false;
        var result = Drive(
            () => dialog.ShowDialog(),
            (window, message, tick) =>
            {
                CheckLinkRefreshTimeout(tick, UnexpandedTimeoutTick, stage, window);
                if (message || tick < SelectionTick)
                {
                    return;
                }

                var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                if (tree == 0)
                {
                    return;
                }

                if (stage == 0 && TreeRowFolder(tree, $"0:{BulkInitialCount}") == kept &&
                    IsOnlyTreePathSelected(tree, $"0:{BulkInitialCount}:0") && IsExpanded(tree, $"0:{BulkInitialCount}"))
                {
                    UpdateBulkFolders(root);
                    stage = 1;
                }
                else if (stage == 1 && TreeRowFolder(tree, $"0:{BulkFinalCount}") == kept && TreeRowFolder(tree, $"0:{BulkFinalCount + 1}") is null)
                {
                    ordered = BulkRowsAreOrdered(tree, root);
                    preserved = CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, $"0:{BulkFinalCount}:0") && IsExpanded(tree, $"0:{BulkFinalCount}");
                    NativeMethods.Respond(window, Cancel);
                    stage = BulkCompletedStage;
                }
            },
            UnexpandedTimeoutTick);
        return (result, ordered, preserved);
    }

    /// <summary>Creates interleaved folders and removes some existing folders.</summary>
    /// <param name="root">The tree root.</param>
    private static void UpdateBulkFolders(string root)
    {
        for (var index = 0; index < BulkInitialCount; index++)
        {
            _ = Directory.CreateDirectory(BulkPath(root, (index * BulkStride) + 1));
            if (index < BulkRemovedCount)
            {
                Directory.Delete(BulkPath(root, index * BulkStride));
            }
        }
    }

    /// <summary>Checks each numbered row against its expected ordinal position.</summary>
    /// <param name="tree">The GTK tree.</param>
    /// <param name="root">The tree root.</param>
    /// <returns>Whether all rows appear in order.</returns>
    private static bool BulkRowsAreOrdered(nint tree, string root)
    {
        var row = 0;
        for (var index = 0; index < BulkInitialCount * BulkStride; index++)
        {
            if ((index % BulkStride) == 0 && index < BulkRemovedCount * BulkStride)
            {
                continue;
            }

            if (TreeRowFolder(tree, $"0:{row}") != BulkPath(root, index))
            {
                return false;
            }

            row++;
        }

        return row == BulkFinalCount;
    }

    /// <summary>Builds one ordinally sortable numbered directory name.</summary>
    /// <param name="root">The tree root.</param>
    /// <param name="index">The directory index.</param>
    /// <returns>The directory path.</returns>
    private static string BulkPath(string root, int index) => Path.Combine(root, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"d-{index:D3}"));

    /// <summary>Verifies the ordered rows and retained expanded selection.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTreeBulk((bool? Result, bool Ordered, bool Preserved) observed)
    {
        await Assert.That(observed.Ordered).IsTrue();
        await Assert.That(observed.Preserved).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }
}
