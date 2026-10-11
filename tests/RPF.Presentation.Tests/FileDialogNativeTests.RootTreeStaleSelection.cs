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
    /// <summary>Checks that a delayed old selection cannot overwrite an edit made during tree navigation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyRootTreeStaleSelection()
    {
        var root = Directory.CreateTempSubdirectory("rpf-root-stale-selection-");
        try
        {
            var previous = root.CreateSubdirectory("previous");
            var target = root.CreateSubdirectory("target");
            var oldChild = previous.CreateSubdirectory("old-child").FullName;
            var editedChild = target.CreateSubdirectory(StaleChosenName).FullName;
            var freshChild = target.CreateSubdirectory("fresh-child").FullName;
            foreach (var (notification, expected, submit) in new[] { (oldChild, editedChild, true), (freshChild, freshChild, false) })
            {
                var dialog = new OpenFolderDialog
                {
                    RootDirectory = root.FullName,
                    InitialDirectory = previous.FullName,
                    AddToRecent = false,
                };
                var observation = RunOnGtkWorker(() => ObserveRootTreeSelectionNotification(dialog, target.FullName, oldChild, notification, submit));
                await Assert.That(observation.FolderAtEdit).IsEqualTo(previous.FullName);
                await Assert.That(observation.Before).IsEqualTo(StaleChosenName);
                await Assert.That(observation.After).IsEqualTo(Path.GetFileName(expected));
                await Assert.That(observation.Accepted).IsEqualTo(submit);
                if (submit)
                {
                    await Assert.That(observation.Names).IsEquivalentTo([expected]);
                }
            }

            var noEditDialog = new OpenFolderDialog { RootDirectory = root.FullName, InitialDirectory = previous.FullName, AddToRecent = false };
            var noEdit = RunOnGtkWorker(() => ObserveRootTreeSelectionNotification(noEditDialog, target.FullName, oldChild, oldChild, submit: true, edit: false));
            await Assert.That(noEdit.FolderAtEdit).IsEqualTo(previous.FullName);
            await Assert.That(noEdit.Before).IsEqualTo(target.Name);
            await Assert.That(noEdit.After).IsEqualTo(target.Name);
            await Assert.That(noEdit.Captured).IsEquivalentTo([target.FullName]);
            await Assert.That(noEdit.Accepted).IsTrue();
            await Assert.That(noEdit.Names).IsEquivalentTo([target.FullName]);

            var early = RunOnGtkWorker(() => ObserveRootTreeSelectionNotification(noEditDialog, target.FullName, oldChild, oldChild, submit: true, edit: false, early: true));
            await Assert.That(early.SnapshotAtRequest).IsEquivalentTo([oldChild]);
            await Assert.That(early.Before).IsEqualTo(target.Name);
            await Assert.That(early.After).IsEqualTo(target.Name);
            await Assert.That(early.Accepted).IsTrue();
            await Assert.That(early.Names).IsEquivalentTo([target.FullName]);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Edits during native tree navigation and delivers a selection snapshot after GTK commits the target folder.</summary>
    /// <param name="dialog">The rooted dialog options.</param>
    /// <param name="target">The destination in the tree.</param>
    /// <param name="oldChild">The child selected in the previous folder.</param>
    /// <param name="notification">The selection path reported after navigation.</param>
    /// <param name="submit">Whether to accept the edited name after the notification.</param>
    /// <param name="edit">Whether to edit the folder name before navigation commits.</param>
    /// <param name="early">Whether to deliver the selection before the folder notification.</param>
    /// <returns>The folder at edit time, the entry around the notification, and the acceptance result.</returns>
    private static (string? FolderAtEdit, string? Before, string? After, bool Accepted, string[] Names, string[] Captured, string[] SnapshotAtRequest) ObserveRootTreeSelectionNotification(
        OpenFolderDialog dialog,
        string target,
        string oldChild,
        string notification,
        bool submit,
        bool edit = true,
        bool early = false)
    {
        const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Instance;
        using var backend = CreateBackend(dialog);
        var state = Backend.GetField("_folderNameEntry", Instance)!.GetValue(backend)!;
        var notify = state.GetType().GetMethod("ApplySelectionNotification", Instance)!;
        var capture = state.GetType().GetMethod("CaptureSelection", Instance)!;
        var previousSelection = state.GetType().GetField("_previousFolderSelection", Instance)!;
        var currentFolder = state.GetType().GetField("_currentFolder", Instance)!;
        var committed = state.GetType().GetField("_treeNavigationCommitted", Instance)!;
        var folderChanged = state.GetType().GetMethod("OnFolderChanged", Instance)!;
        var driver = new RootTreeStaleSelectionDriver(
            dialog.InitialDirectory,
            target,
            oldChild,
            (folder =>
            {
                if (early)
                {
                    currentFolder.SetValue(state, dialog.InitialDirectory);
                    committed.SetValue(state, false);
                }

                _ = notify.Invoke(state, [new List<string> { notification }, folder]);
            },
            window =>
            {
                if (!early)
                {
                    return;
                }

                _ = folderChanged.Invoke(state, [FileChooser(window), (nint)0]);
            },
            () => previousSelection.GetValue(state) is List<string> selected ? [.. selected] : [],
            window => CaptureOldTreeSelection(capture, state, window, oldChild)),
            submit,
            edit);
        var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, driver.Tick);
        var names = (string[])Backend.GetProperty("FileNames", Instance)!.GetValue(backend)!;
        return (driver.FolderAtEdit, driver.Before, driver.After, accepted, names, driver.Captured, driver.SnapshotAtRequest);
    }

    /// <summary>Captures a delayed native old-child snapshot after the tree destination commits.</summary>
    /// <param name="capture">The entry's snapshot method.</param>
    /// <param name="state">The entry object.</param>
    /// <param name="window">The chooser window.</param>
    /// <param name="oldChild">The stale child path.</param>
    /// <returns>The paths produced by the captured selection resolver.</returns>
    private static string[] CaptureOldTreeSelection(MethodInfo capture, object state, nint window, string oldChild)
    {
        var paths = new List<string> { oldChild };
        var resolver = (Func<Func<bool>, List<string>>?)capture.Invoke(state, [FileChooser(window), paths, (Func<List<string>>)(() => new(paths)), (Func<bool>)(static () => true), null, false]);
        return resolver is null ? [] : [.. resolver(static () => false)];
    }

    /// <summary>Drives an edit and delayed selection across a native tree navigation.</summary>
    /// <param name="previous">The chooser's initial folder.</param>
    /// <param name="target">The tree navigation target.</param>
    /// <param name="oldChild">The child to select before navigating.</param>
    /// <param name="callbacks">Operations for delivering and observing native state.</param>
    /// <param name="submit">Whether to submit the preserved edit.</param>
    /// <param name="edit">Whether to edit before the destination is reached.</param>
    private sealed class RootTreeStaleSelectionDriver(
        string previous,
        string target,
        string oldChild,
        (Action<string> Notify, Action<nint> Complete, Func<string[]> Snapshot, Func<nint, string[]> Capture) callbacks,
        bool submit,
        bool edit)
    {
        /// <summary>The target's path in the tree.</summary>
        private const string TargetTreePath = "0:1";

        /// <summary>The maximum ticks allowed for navigation and acceptance after the edit.</summary>
        private const int CancelAfterEditTicks = 80;

        /// <summary>The tick when the name was edited.</summary>
        private int? _editTick;

        /// <summary>Gets the native folder when the name was edited.</summary>
        public string? FolderAtEdit { get; private set; }

        /// <summary>Gets the entry text after navigation and before the notification.</summary>
        public string? Before { get; private set; }

        /// <summary>Gets the entry text after the notification.</summary>
        public string? After { get; private set; }

        /// <summary>Gets the captured result from an old-child snapshot.</summary>
        public string[] Captured { get; private set; } = [];

        /// <summary>Gets the prior selection retained when tree navigation began.</summary>
        public string[] SnapshotAtRequest { get; private set; } = [];

        /// <summary>Advances the native chooser interaction.</summary>
        /// <param name="window">The active GTK window.</param>
        /// <param name="message">Whether the window is a message dialog.</param>
        /// <param name="tick">The current driver tick.</param>
        public void Tick(nint window, bool message, int tick)
        {
            if (message || (_editTick is { } edited && tick - edited >= CancelAfterEditTicks))
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (tick < SelectionTick || entry == 0)
            {
                return;
            }

            var folder = CurrentFolder(window);
            if (_editTick is not null)
            {
                if (After is null && folder == target)
                {
                    DeliverNotification(window, entry);
                }

                return;
            }

            if (folder != previous)
            {
                return;
            }

            StartNavigationAndEdit(window, entry, tick);
        }

        /// <summary>Selects a child, starts tree navigation, and edits the entry in the same tick.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="entry">The native folder-name entry.</param>
        /// <param name="tick">The current driver tick.</param>
        private void StartNavigationAndEdit(nint window, nint entry, int tick)
        {
            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0)
            {
                return;
            }

            ExpandHiddenRoot(tree);
            if (TreeRowFolder(tree, TargetTreePath) != target || !SelectChild(window, oldChild) || EntryText(entry) != Path.GetFileName(oldChild))
            {
                return;
            }

            ExpandAndSelect(tree, "0", TargetTreePath);
            SnapshotAtRequest = callbacks.Snapshot();
            FolderAtEdit = CurrentFolder(window);
            _editTick = tick;
            if (!edit)
            {
                return;
            }

            _ = Call("SetEntryText", entry, StaleChosenName);
        }

        /// <summary>Delivers the snapshot after navigation and observes the resulting text.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="entry">The native folder-name entry.</param>
        private void DeliverNotification(nint window, nint entry)
        {
            Before = EntryText(entry);
            callbacks.Notify(target);
            After = EntryText(entry);
            callbacks.Complete(window);
            if (!edit)
            {
                Captured = callbacks.Capture(window);
            }

            if (submit && After == (edit ? StaleChosenName : Path.GetFileName(target)))
            {
                ClickFolderSelect(window);
            }
            else
            {
                NativeMethods.Respond(window, Cancel);
            }
        }
    }
}
