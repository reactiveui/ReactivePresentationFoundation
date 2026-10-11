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
    /// <summary>Checks that only a reordered copy of the previous selection leaves the edit intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyStaleMultiselection()
    {
        var root = Directory.CreateTempSubdirectory("rpf-stale-multiselection-");
        try
        {
            var previous = root.CreateSubdirectory("previous");
            var current = root.CreateSubdirectory("current");
            var first = previous.CreateSubdirectory("first").FullName;
            var second = previous.CreateSubdirectory("second").FullName;
            var edited = current.CreateSubdirectory(StaleChosenName).FullName;
            var unrelated = root.CreateSubdirectory("unrelated").FullName;

            var reordered = RunOnGtkWorker(() => ObserveStaleMultiselection(previous.FullName, current.FullName, static paths => [paths[1], paths[0]], submit: true));
            await Assert.That(reordered.Previous).IsEquivalentTo([first, second]);
            await Assert.That(reordered.Before).IsEqualTo(StaleChosenName);
            await Assert.That(reordered.After).IsEqualTo(StaleChosenName);
            await Assert.That(reordered.Accepted).IsTrue();
            await Assert.That(reordered.Names).IsEquivalentTo([edited]);

            (string[] Paths, string Entry)[] distinct =
            [
                ([first], "first"),
                ([first, first], "\"first\" \"first\""),
                ([second, first, second], "\"second\" \"first\" \"second\""),
                ([first, unrelated], "\"first\" \"unrelated\""),
            ];
            foreach (var (paths, expected) in distinct)
            {
                var observation = RunOnGtkWorker(() => ObserveStaleMultiselection(previous.FullName, current.FullName, _ => [.. paths], submit: false));
                await Assert.That(observation.Previous).IsEquivalentTo([first, second]);
                await Assert.That(observation.Before).IsEqualTo(StaleChosenName);
                await Assert.That(observation.After).IsEqualTo(expected);
            }

            var search = RunOnGtkWorker(() => ObserveStaleMultiselection(previous.FullName, current.FullName, static paths => [paths[1], paths[0]], submit: false, search: true));
            var noFolder = RunOnGtkWorker(() => ObserveStaleMultiselection(previous.FullName, current.FullName, static paths => [paths[1], paths[0]], submit: false, noFolder: true));
            await Assert.That(search.Before).IsEqualTo(StaleChosenName);
            await Assert.That(noFolder.Before).IsEqualTo(StaleChosenName);
            await Assert.That(search.After).IsEqualTo(FormatReorderedSelection(search.Previous));
            await Assert.That(noFolder.After).IsEqualTo(FormatReorderedSelection(noFolder.Previous));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Formats the two observed names in reverse notification order.</summary>
    /// <param name="paths">The original native order.</param>
    /// <returns>The expected entry text.</returns>
    private static string FormatReorderedSelection(string[] paths) => $"\"{Path.GetFileName(paths[1])}\" \"{Path.GetFileName(paths[0])}\"";

    /// <summary>Injects a selection snapshot after selecting two native rows, navigating, and editing the entry.</summary>
    /// <param name="previous">The folder containing the original two selections.</param>
    /// <param name="current">The folder visited after selecting the rows.</param>
    /// <param name="createNotification">Constructs the selection notification from the original GTK order.</param>
    /// <param name="submit">Whether to submit the edited entry after the notification.</param>
    /// <param name="search">Whether to enable the native search view first.</param>
    /// <param name="noFolder">Whether the notification reports no current folder.</param>
    /// <returns>The native selections, entry text, and dialog outcome.</returns>
    private static (string[] Previous, string? Before, string? After, bool Accepted, string[] Names) ObserveStaleMultiselection(
        string previous,
        string current,
        Func<string[], List<string>> createNotification,
        bool submit,
        bool search = false,
        bool noFolder = false)
    {
        const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Instance;
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = previous, Multiselect = true, AddToRecent = false });
        var state = Backend.GetField("_folderNameEntry", Instance)!.GetValue(backend)!;
        var notify = state.GetType().GetMethod("ApplySelectionNotification", Instance)!;
        var lastSelected = state.GetType().GetField("_lastSelected", Instance)!;
        var selectionRequested = false;
        var selection = Array.Empty<string>();
        string? before = null;
        string? after = null;
        var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (tick < SelectionTick || after is not null)
            {
                return;
            }

            var folder = CurrentFolder(window);
            if (selection.Length == 0 && folder == previous && PrepareMultipleSelection(window, ref selectionRequested))
            {
                var observed = ReadObservedMultiselection(state, lastSelected, window);
                if (observed is null)
                {
                    return;
                }

                selection = observed;
                _ = NativeMethods.SetCurrentFolder(window, current);
            }
            else if (selection.Length != 0 && folder == current)
            {
                var entry = FindFolderNameEntry(window);
                _ = Call("SetEntryText", entry, StaleChosenName);
                before = EntryText(entry);
                EnableMultiselectionSearch(state, search);
                _ = notify.Invoke(state, [createNotification(selection), noFolder ? null : current]);
                after = EntryText(entry);
                if (submit)
                {
                    ClickFolderSelect(window);
                }
                else
                {
                    NativeMethods.Respond(window, Cancel);
                }
            }
        });
        var names = (string[])Backend.GetProperty("FileNames", Instance)!.GetValue(backend)!;
        return (selection, before, after, accepted, names);
    }

    /// <summary>Reads the remembered selection once GTK reports both selected rows.</summary>
    /// <param name="state">The folder-name state.</param>
    /// <param name="lastSelected">The field containing its last selection.</param>
    /// <param name="window">The chooser.</param>
    /// <returns>The remembered order, or null while GTK is still updating it.</returns>
    private static string[]? ReadObservedMultiselection(object state, FieldInfo lastSelected, nint window)
    {
        var selected = SelectedNames(window);
        return lastSelected.GetValue(state) is List<string> { Count: MultiNameFolderCount } observed &&
            selected.Length == MultiNameFolderCount && observed.Contains(selected[0]) && observed.Contains(selected[1]) ? [.. observed] : null;
    }

    /// <summary>Enables the chooser's search view when requested by a control case.</summary>
    /// <param name="state">The folder-name state.</param>
    /// <param name="search">Whether the search view is required.</param>
    private static void EnableMultiselectionSearch(object state, bool search)
    {
        if (!search)
        {
            return;
        }

        var findChooser = state.GetType().GetMethod("FindChooserWidget", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var chooser = (nint)findChooser.Invoke(state, null)!;
        Require(chooser != 0, "The GTK chooser widget was not found.");
        EnableChooserSearch(state, findChooser);
        NativeMethods.GetRecentBoolean(chooser, "search-mode", out var enabled, 0);
        Require(enabled != 0, "GTK did not enter search mode.");
    }
}
