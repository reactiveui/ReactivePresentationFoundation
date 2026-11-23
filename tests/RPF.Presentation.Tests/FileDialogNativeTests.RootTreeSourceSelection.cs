// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Distinguishes an unchanged source notification from a new source selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyRootTreeSourceSelectionNotifications()
    {
        var root = Directory.CreateTempSubdirectory("rpf-root-source-selection-");
        try
        {
            var previous = root.CreateSubdirectory("previous");
            var target = root.CreateSubdirectory("target").FullName;
            var oldChild = previous.CreateSubdirectory("old-child").FullName;
            var otherChild = previous.CreateSubdirectory("other-child").FullName;
            var repeated = RunOnGtkWorker(() => ObserveTreeSourceSelection(root.FullName, previous.FullName, target, oldChild, oldChild, clear: false));
            var reselected = RunOnGtkWorker(() => ObserveTreeSourceSelection(root.FullName, previous.FullName, target, oldChild, oldChild, clear: true));
            var changed = RunOnGtkWorker(() => ObserveTreeSourceSelection(root.FullName, previous.FullName, target, oldChild, otherChild, clear: false));
            var clearedBefore = RunOnGtkWorker(() => ObserveTreeSourceSelection(root.FullName, previous.FullName, target, oldChild, oldChild, clear: false, clearBefore: true));
            await Assert.That(repeated.Observed).IsTrue();
            await Assert.That(reselected.Observed).IsTrue();
            await Assert.That(changed.Observed).IsTrue();
            await Assert.That(clearedBefore.Observed).IsTrue();
            await Assert.That(repeated.Target).IsEqualTo(target);
            await Assert.That(reselected.Target).IsNull();
            await Assert.That(changed.Target).IsNull();
            await Assert.That(clearedBefore.Target).IsNull();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Reports the pending tree target after a source-folder selection notification.</summary>
    /// <param name="root">The tree root.</param>
    /// <param name="previous">The preceding folder.</param>
    /// <param name="target">The requested tree folder.</param>
    /// <param name="oldChild">The existing selected child.</param>
    /// <param name="reported">The reported child path.</param>
    /// <param name="clear">Whether a clear precedes the selection.</param>
    /// <param name="clearBefore">Whether the selection was cleared before the tree request.</param>
    /// <returns>Whether the notification ran and the tree target retained afterward.</returns>
    private static (bool Observed, string? Target) ObserveTreeSourceSelection(string root, string previous, string target, string oldChild, string reported, bool clear, bool clearBefore = false)
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        using var backend = CreateBackend(new OpenFolderDialog { RootDirectory = root, InitialDirectory = previous, AddToRecent = false });
        var state = Backend.GetField("_folderNameEntry", Instance)!.GetValue(backend)!;
        var notify = state.GetType().GetMethod("ApplySelectionNotification", Instance)!;
        var pending = state.GetType().GetField("_treeNavigationTarget", Instance)!;
        var observed = false;
        string? result = null;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || observed)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (tick < SelectionTick || CurrentFolder(window) != previous || !SelectChild(window, oldChild))
            {
                return;
            }

            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0)
            {
                return;
            }

            ExpandHiddenRoot(tree);
            if (TreeRowFolder(tree, "0:1") != target || EntryText(FindFolderNameEntry(window)) != Path.GetFileName(oldChild))
            {
                return;
            }

            if (clearBefore)
            {
                _ = notify.Invoke(state, [new List<string>(), null]);
            }

            ExpandAndSelect(tree, "0", "0:1");
            if (clear)
            {
                _ = notify.Invoke(state, [new List<string>(), null]);
            }

            _ = notify.Invoke(state, [new List<string> { reported }, previous]);
            result = (string?)pending.GetValue(state);
            observed = true;
            NativeMethods.Respond(window, Cancel);
        });
        return (observed, result);
    }
}
