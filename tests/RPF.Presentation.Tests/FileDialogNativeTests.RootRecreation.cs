// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The root has been replaced and must be reconciled.</summary>
    private const int RootReplacementStage = 2;

    /// <summary>A subsequent change must be detected on the new root.</summary>
    private const int RootWatchStage = 3;

    /// <summary>The scenario has completed.</summary>
    private const int RootCompleteStage = 4;

    /// <summary>Tests root replacement and subsequent changes while the chooser remains elsewhere.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>Whether both replacement and later changes were observed.</returns>
    private static (bool? Result, bool Replaced, bool Watched) ExerciseRootRecreation(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "recreated-root")).FullName;
        var old = Directory.CreateDirectory(Path.Combine(root, "old")).FullName;
        var moved = Path.Combine(parent, "moved-root");
        var replacement = Path.Combine(root, "new");
        var later = Path.Combine(root, "later");
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = parent, AddToRecent = false };
        var stage = 0;
        var replaced = false;
        var watched = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (tick >= RefreshTimeoutTick)
            {
                throw new InvalidOperationException($"Root recreation stalled at stage {stage}.");
            }

            if (message || tick < SelectionTick)
            {
                return;
            }

            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0)
            {
                return;
            }

            if (stage == 0)
            {
                ExpandRoot(tree);
                stage = 1;
            }
            else if (stage == 1 && TreeRowFolder(tree, "0:0") == old)
            {
                Directory.Move(root, moved);
                _ = Directory.CreateDirectory(replacement);
                stage = RootReplacementStage;
            }
            else if (stage == RootReplacementStage && TreeRowFolder(tree, "0:0") == replacement)
            {
                replaced = true;
                _ = Directory.CreateDirectory(later);
                _ = Directory.CreateDirectory(Path.Combine(moved, "obsolete"));
                stage = RootWatchStage;
            }
            else if (stage == RootWatchStage && TreeRowFolder(tree, "0:0") == later && TreeRowFolder(tree, "0:1") == replacement && TreeRowFolder(tree, "0:2") is null)
            {
                watched = true;
                NativeMethods.Respond(window, Cancel);
                stage = RootCompleteStage;
            }
        });
        return (result, replaced, watched);
    }

    /// <summary>Expands the root without changing chooser selection.</summary>
    /// <param name="tree">The GTK tree.</param>
    private static void ExpandRoot(nint tree)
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
    }

    /// <summary>Verifies root recreation and watcher rebinding.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootRecreation((bool? Result, bool Replaced, bool Watched) observed)
    {
        await Assert.That(observed.Replaced).IsTrue();
        await Assert.That(observed.Watched).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }
}
