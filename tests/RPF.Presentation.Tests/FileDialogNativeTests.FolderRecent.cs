// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks the default recent manager after accepted, vetoed and cancelled folder choices.</summary>
    /// <param name="root">The test-owned directory containing the distinct selections.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRecentItems(string root)
    {
        var selectedEnabled = ExerciseFolderRecent(root, "selected-enabled", typed: false, addToRecent: true, veto: false, cancel: false);
        var selectedDisabled = ExerciseFolderRecent(root, "selected-disabled", typed: false, addToRecent: false, veto: false, cancel: false);
        var typedEnabled = ExerciseFolderRecent(root, "typed-enabled 日本語 100%", typed: true, addToRecent: true, veto: false, cancel: false);
        var typedDisabled = ExerciseFolderRecent(root, "typed-disabled", typed: true, addToRecent: false, veto: false, cancel: false);
        var vetoed = ExerciseFolderRecent(root, "vetoed", typed: false, addToRecent: true, veto: true, cancel: false);
        var cancelled = ExerciseFolderRecent(root, "cancelled", typed: true, addToRecent: true, veto: false, cancel: true);
        var changedOff = ExerciseFolderRecent(root, "changed-off", typed: true, addToRecent: true, veto: false, cancel: false, changeOption: true);
        var changedOn = ExerciseFolderRecent(root, "changed-on", typed: true, addToRecent: false, veto: false, cancel: false, changeOption: true);

        foreach (var observation in new[] { selectedEnabled, selectedDisabled, typedEnabled, typedDisabled, vetoed, cancelled })
        {
            await Assert.That(observation.Before).IsFalse();
            await Assert.That(observation.BeforeResponse).IsFalse();
            await Assert.That(observation.DuringFolderOk).IsFalse();
        }

        await Assert.That(selectedEnabled.Result).IsTrue();
        await Assert.That(selectedEnabled.Selected).IsEqualTo(selectedEnabled.Path);
        await Assert.That(selectedEnabled.After).IsTrue();
        await Assert.That(selectedDisabled.Result).IsTrue();
        await Assert.That(selectedDisabled.Selected).IsEqualTo(selectedDisabled.Path);
        await Assert.That(selectedDisabled.After).IsFalse();
        await Assert.That(typedEnabled.Result).IsTrue();
        await Assert.That(typedEnabled.Selected).IsEqualTo(typedEnabled.Path);
        await Assert.That(typedEnabled.After).IsTrue();
        await Assert.That(typedDisabled.Result).IsTrue();
        await Assert.That(typedDisabled.Selected).IsEqualTo(typedDisabled.Path);
        await Assert.That(typedDisabled.After).IsFalse();
        await Assert.That(vetoed.Result).IsFalse();
        await Assert.That(vetoed.EventCount).IsEqualTo(1);
        await Assert.That(vetoed.After).IsFalse();
        await Assert.That(cancelled.Result).IsFalse();
        await Assert.That(cancelled.EventCount).IsEqualTo(0);
        await Assert.That(cancelled.After).IsFalse();
        await Assert.That(changedOff.Result).IsTrue();
        await Assert.That(changedOff.After).IsTrue();
        await Assert.That(changedOn.Result).IsTrue();
        await Assert.That(changedOn.After).IsFalse();
    }

    /// <summary>Drives one real chooser and inspects its folder's recent-item state.</summary>
    /// <param name="root">The chooser's initial directory.</param>
    /// <param name="name">The unique child name.</param>
    /// <param name="typed">Whether the child is typed rather than selected.</param>
    /// <param name="addToRecent">The public recent-item option.</param>
    /// <param name="veto">Whether the application vetoes selection.</param>
    /// <param name="cancel">Whether the chooser is cancelled without accepting.</param>
    /// <param name="changeOption">Whether the callback changes the option after the chooser opens.</param>
    /// <returns>The public result and recent-manager observations.</returns>
    private static (bool? Result, string Path, string Selected, bool Before, bool BeforeResponse, bool DuringFolderOk, bool After, int EventCount) ExerciseFolderRecent(
        string root,
        string name,
        bool typed,
        bool addToRecent,
        bool veto,
        bool cancel,
        bool changeOption = false)
    {
        var path = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
        var uri = new Uri(path).AbsoluteUri;
        var manager = NativeMethods.DefaultRecentManager();
        var before = NativeMethods.HasRecentItem(manager, uri) != 0;
        var beforeResponse = true;
        var duringFolderOk = false;
        var eventCount = 0;
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = addToRecent };
        dialog.FolderOk += (_, args) =>
        {
            eventCount++;
            duringFolderOk |= NativeMethods.HasRecentItem(manager, uri) != 0;
            dialog.AddToRecent = changeOption ? !addToRecent : addToRecent;
            args.Cancel = veto;
        };

        var prepared = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            if (veto && eventCount != 0)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0)
            {
                return;
            }

            if (!prepared)
            {
                prepared = PrepareRecentSelection(window, entry, path, name, typed);
                return;
            }

            beforeResponse = NativeMethods.HasRecentItem(manager, uri) != 0;
            if (cancel)
            {
                NativeMethods.Respond(window, Cancel);
            }
            else
            {
                ClickFolderSelect(window);
            }
        });

        var expectItem = addToRecent && !veto && !cancel;
        var after = WaitForRecentItem(manager, uri, expectItem);
        return (result, path, dialog.FolderName, before, beforeResponse, duringFolderOk, after, eventCount);
    }

    /// <summary>Enters or selects a folder for the recent-history scenario.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="entry">The name entry.</param>
    /// <param name="path">The absolute folder path.</param>
    /// <param name="name">The relative folder name.</param>
    /// <param name="typed">Whether to enter text.</param>
    /// <returns>Whether the selection is ready.</returns>
    private static bool PrepareRecentSelection(nint window, nint entry, string path, string name, bool typed)
    {
        if (typed)
        {
            _ = Call("SetEntryText", entry, name);
            return true;
        }

        _ = Call("SetFileName", window, path);
        return SelectedNames(window).Contains(path, StringComparer.Ordinal);
    }

    /// <summary>Pumps GTK while asynchronous recent-item metadata is resolved.</summary>
    /// <param name="manager">The default recent manager.</param>
    /// <param name="uri">The unique folder URI.</param>
    /// <param name="expectItem">Whether to wait for the item to appear.</param>
    /// <returns>Whether the item appeared within the bounded observation period.</returns>
    private static bool WaitForRecentItem(nint manager, string uri, bool expectItem)
    {
        const int ExpectedTimeoutMilliseconds = 3000;
        const int AbsentObservationMilliseconds = 1000;
        const int PollMilliseconds = 10;
        var timeout = expectItem ? ExpectedTimeoutMilliseconds : AbsentObservationMilliseconds;
        var started = Stopwatch.GetTimestamp();
        do
        {
            _ = NativeMethods.IterateRecentContext(0, 0);
            if (NativeMethods.HasRecentItem(manager, uri) != 0)
            {
                return true;
            }

            Thread.Sleep(PollMilliseconds);
        }
        while (Stopwatch.GetElapsedTime(started).TotalMilliseconds < timeout);

        return NativeMethods.HasRecentItem(manager, uri) != 0;
    }

    /// <summary>Declares the default GTK recent manager accessor.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets GTK's borrowed default recent manager.</summary>
        /// <returns>The default manager.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_recent_manager_get_default")]
        internal static partial nint DefaultRecentManager();

        /// <summary>Processes a pending GLib event without blocking.</summary>
        /// <param name="context">Zero for the default context.</param>
        /// <param name="mayBlock">Whether the call may wait for an event.</param>
        /// <returns>Whether an event was dispatched.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_main_context_iteration")]
        internal static partial int IterateRecentContext(nint context, int mayBlock);
    }
}
