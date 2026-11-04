// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that a cyclic link does not prevent a live listing from refreshing.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The observed refresh and selection states.</returns>
    private static (bool? Result, bool Added, bool Repaired, bool Preserved) ExerciseFolderRootTreeCyclicLink(string parent)
    {
        const int waitingForAdded = 1;
        const int waitingForRepair = 2;
        const int completed = 3;
        var root = Directory.CreateDirectory(Path.Combine(parent, "cycle-refresh-root")).FullName;
        var kept = Directory.CreateDirectory(Path.Combine(root, "m-kept")).FullName;
        var selected = Directory.CreateDirectory(Path.Combine(kept, "nested")).FullName;
        var link = Path.Combine(root, "a-loop");
        var added = Path.Combine(root, "b-added");
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = selected, AddToRecent = false };
        var stage = 0;
        var sawAdded = false;
        var sawRepaired = false;
        var preserved = true;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (tick >= RefreshTimeoutTick)
            {
                throw new InvalidOperationException($"Cyclic-link refresh stalled at stage {stage}, folder {CurrentFolder(window)}.");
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

            if (stage == 0 && CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:0:0") && IsExpanded(tree, "0:0"))
            {
                _ = Directory.CreateSymbolicLink(link, link);
                _ = Directory.CreateDirectory(added);
                stage = waitingForAdded;
            }
            else if (stage == waitingForAdded && TreeRowFolder(tree, "0:0") == added && TreeRowFolder(tree, "0:1") == kept && TreeRowFolder(tree, "0:2") is null)
            {
                sawAdded = true;
                preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:1:0") && IsExpanded(tree, "0:1");
                File.Delete(link);
                _ = Directory.CreateSymbolicLink(link, added);
                stage = waitingForRepair;
            }
            else if (stage == waitingForRepair && TreeRowFolder(tree, "0:0") == link && TreeRowFolder(tree, "0:1") == added && TreeRowFolder(tree, "0:2") == kept && TreeRowFolder(tree, "0:3") is null)
            {
                sawRepaired = true;
                preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:2:0") && IsExpanded(tree, "0:2");
                NativeMethods.Respond(window, Cancel);
                stage = completed;
            }
        });
        return (result, sawAdded, sawRepaired, preserved);
    }

    /// <summary>Verifies both refreshes and the retained selection.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTreeCyclicLink((bool? Result, bool Added, bool Repaired, bool Preserved) observed)
    {
        await Assert.That(observed.Added).IsTrue();
        await Assert.That(observed.Repaired).IsTrue();
        await Assert.That(observed.Preserved).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }
}
