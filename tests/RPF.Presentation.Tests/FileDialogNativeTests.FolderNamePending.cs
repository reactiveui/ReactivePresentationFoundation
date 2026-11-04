// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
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
        var entryState = Backend.GetField("_folderNameEntry", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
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
}
