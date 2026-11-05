// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The backend field containing the GTK folder entry.</summary>
    private const string FolderNameEntryField = "_folderNameEntry";

    /// <summary>A native GTK entry change signal.</summary>
    /// <param name="entry">The emitting entry.</param>
    /// <param name="data">Unused signal data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void FolderEntryChanged(nint entry, nint data);

    /// <summary>Checks acceptance while a folder-change notification is pending.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPendingFolderNavigation(string root)
    {
        var oldFolder = Directory.CreateDirectory(Path.Combine(root, "pending-old")).FullName;
        var folder = Directory.CreateDirectory(Path.Combine(root, "pending-new")).FullName;
        var oldChild = Directory.CreateDirectory(Path.Combine(oldFolder, "child")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, "child")).FullName;
        var second = Directory.CreateDirectory(Path.Combine(folder, "second")).FullName;
        var empty = ObservePendingFolderNavigation(oldFolder, folder, oldChild, []);
        var current = ObservePendingFolderNavigation(oldFolder, folder, oldChild, [folder]);
        var fresh = ObservePendingFolderNavigation(oldFolder, folder, oldChild, [child]);
        var stale = ObservePendingFolderNavigation(oldFolder, folder, oldChild, [oldChild]);
        var mixed = ObservePendingFolderNavigation(oldFolder, folder, oldChild, [child, oldChild], multiselect: true);
        var multiple = ObservePendingFolderNavigation(oldFolder, folder, oldChild, [child, second], multiselect: true);
        var native = ObservePendingFolderNavigation(oldFolder, folder, oldChild, [oldChild], useEntry: false);
        var initial = ObservePendingFolderNavigation(null, folder, oldChild, [folder]);
        var edited = ObservePendingFolderNavigation(folder, folder, oldChild, [folder]);
        var vetoFolder = ExercisePendingNavigationVeto(root, selectChild: false);
        var vetoChild = ExercisePendingNavigationVeto(root, selectChild: true);
        var reentrant = ExerciseReentrantNavigationEdit(root);
        var truncated = ObserveTruncatedSelection(folder);
        await Assert.That(empty.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(current.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(current.Retry).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(fresh.First).IsEquivalentTo([child], CollectionOrdering.Matching);
        await Assert.That(fresh.Retry).IsEquivalentTo([child], CollectionOrdering.Matching);
        await Assert.That(stale.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(mixed.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(multiple.First).IsEquivalentTo([child, second], CollectionOrdering.Matching);
        await Assert.That(multiple.Retry).IsEquivalentTo([child, second], CollectionOrdering.Matching);
        await Assert.That(native.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(initial.First).IsEquivalentTo([oldChild], CollectionOrdering.Matching);
        await Assert.That(edited.First).IsEquivalentTo([oldChild], CollectionOrdering.Matching);
        await Assert.That(vetoFolder.Accepted).IsTrue();
        await Assert.That(vetoFolder.Events).IsEquivalentTo([vetoFolder.Expected, vetoFolder.Expected], CollectionOrdering.Matching);
        await Assert.That(vetoChild.Accepted).IsTrue();
        await Assert.That(vetoChild.Events).IsEquivalentTo([vetoChild.Expected, vetoChild.Expected], CollectionOrdering.Matching);
        await Assert.That(reentrant.Edited).IsTrue();
        await Assert.That(reentrant.Accepted).IsTrue();
        await Assert.That(reentrant.Selected).IsEqualTo(reentrant.Expected);
        await Assert.That(truncated).IsTrue();
    }

    /// <summary>Checks that GTK truncation does not turn a native selection into an entry edit.</summary>
    /// <param name="folder">The chooser's initial folder.</param>
    /// <returns>Whether the complete native selection was retained.</returns>
    private static bool ObserveTruncatedSelection(string folder)
    {
        const int LongNameLength = 70_000;
        var selected = new List<string> { Path.Combine(folder, new('x', LongNameLength)) };
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false });
        var entryState = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var type = entryState.GetType();
        var update = type.GetMethod("UpdateSelection", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var useEntry = type.GetField("_useEntry", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var lastSelected = type.GetField("_lastSelected", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var retained = false;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != folder)
            {
                return;
            }

            _ = update.Invoke(entryState, [selected]);
            var entry = FindFolderNameEntry(window);
            var text = Marshal.PtrToStringUTF8((nint)Call("GetEntryText", entry)!);
            retained = text is not null && text.Length < selected[0].Length && !(bool)useEntry.GetValue(entryState)! &&
                ((List<string>?)lastSelected.GetValue(entryState))?.SequenceEqual(selected) == true;
            NativeMethods.Respond(window, Cancel);
        });
        return retained;
    }

    /// <summary>Edits the entry synchronously during reconciliation of a pending navigation.</summary>
    /// <param name="root">The fixture root.</param>
    /// <returns>The edit and selection observations.</returns>
    private static (bool Edited, bool Accepted, string Selected, string Expected) ExerciseReentrantNavigationEdit(string root)
    {
        const int RetryDelay = 10;
        var old = Directory.CreateDirectory(Path.Combine(root, "reentrant-old")).FullName;
        var folder = Directory.CreateDirectory(Path.Combine(root, "reentrant-current")).FullName;
        var replacement = Directory.CreateDirectory(Path.Combine(root, "reentrant-replacement")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, FolderName = old, AddToRecent = false };
        using var backend = CreateBackend(dialog);
        var entryState = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var currentFolder = entryState.GetType().GetField("_currentFolder", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var edit = new ReentrantEntryEdit(replacement);
        var submittedTick = 0;
        nint nativeEntry = 0;
        nuint signal = 0;
        FolderEntryChanged callback = edit.Handle;
        bool shown;
        try
        {
            shown = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
            {
                edit.Failure?.Throw();
                if (message)
                {
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                if (submittedTick == 0)
                {
                    nativeEntry = FindFolderNameEntry(window);
                    if (tick < SelectionTick || nativeEntry == 0 || CurrentFolder(window) != folder)
                    {
                        return;
                    }

                    signal = (nuint)Call("Connect", nativeEntry, "changed", Marshal.GetFunctionPointerForDelegate(callback), (nint)0, (nint)0, 0)!;
                    currentFolder.SetValue(entryState, old);
                    submittedTick = tick;
                    ClickFolderSelect(window);
                }
                else if (tick == submittedTick + RetryDelay)
                {
                    ClickFolderSelect(window);
                }
            });
        }
        finally
        {
            DisconnectEntrySignal(nativeEntry, signal);
            GC.KeepAlive(callback);
        }

        edit.Failure?.Throw();
        var names = (string[])Backend.GetProperty("FileNames", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        return (edit.Edited, shown, names.Length == 0 ? string.Empty : names[0], replacement);
    }

    /// <summary>Disconnects an installed test signal while the widget remains alive.</summary>
    /// <param name="entry">The native entry.</param>
    /// <param name="signal">The handler identifier, if installed.</param>
    private static void DisconnectEntrySignal(nint entry, nuint signal)
    {
        if (signal == 0)
        {
            return;
        }

        _ = Call("Disconnect", entry, signal);
    }

    /// <summary>Invokes selection resolution with an intentionally unreported navigation.</summary>
    /// <param name="previous">The previous observed folder, or null before the initial notification.</param>
    /// <param name="folder">The native current folder.</param>
    /// <param name="hint">The older entry value.</param>
    /// <param name="selection">The native selection reported at acceptance.</param>
    /// <param name="multiselect">Whether the chooser permits multiple folders.</param>
    /// <param name="useEntry">Whether the old entry overrides the native selection.</param>
    /// <returns>The initial and retried folder paths.</returns>
    private static (string[] First, string[] Retry) ObservePendingFolderNavigation(
        string? previous,
        string folder,
        string hint,
        List<string> selection,
        bool multiselect = false,
        bool useEntry = true)
    {
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, FolderName = hint, Multiselect = multiselect, AddToRecent = false });
        var entryState = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var type = entryState.GetType();
        var currentFolder = type.GetField("_currentFolder", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var useEntryField = type.GetField("_useEntry", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var lastSelected = type.GetField("_lastSelected", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var resolve = type.GetMethod("GetSelection", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var folderChanged = type.GetMethod("OnFolderChanged", BindingFlags.NonPublic | BindingFlags.Instance)!;
        string[]? names = null;
        string[]? retry = null;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != folder)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0)
            {
                return;
            }

            _ = Call("SetEntryText", entry, string.Empty);
            _ = Call("SetEntryText", entry, hint);
            currentFolder.SetValue(entryState, previous);
            useEntryField.SetValue(entryState, useEntry);
            if (!useEntry)
            {
                lastSelected.SetValue(entryState, new List<string> { hint });
            }

            names = [.. (List<string>)resolve.Invoke(entryState, [window, selection])!];
            _ = folderChanged.Invoke(entryState, [window, (nint)0]);
            retry = [.. (List<string>)resolve.Invoke(entryState, [window, new List<string> { folder }])!];
            NativeMethods.Respond(window, Cancel);
        });
        return (names ?? throw new InvalidOperationException("The pending navigation probe did not resolve a selection."), retry!);
    }

    /// <summary>Contains errors at the native signal boundary while editing the entry once.</summary>
    /// <param name="replacement">The desired replacement text.</param>
    private sealed class ReentrantEntryEdit(string replacement)
    {
        /// <summary>Gets whether the signal performed its edit.</summary>
        public bool Edited { get; private set; }

        /// <summary>Gets a failure captured at the native callback boundary.</summary>
        public ExceptionDispatchInfo? Failure { get; private set; }

        /// <summary>Edits the entry only during the first signal.</summary>
        /// <param name="entry">The emitting entry.</param>
        /// <param name="data">The unused signal data.</param>
        public void Handle(nint entry, nint data)
        {
            GC.KeepAlive(data);
            if (Edited)
            {
                return;
            }

            Edited = true;
            try
            {
                _ = Call(EntrySetterName, entry, replacement);
            }
            catch (Exception exception)
            {
                Failure = ExceptionDispatchInfo.Capture(exception);
            }
        }
    }
}
