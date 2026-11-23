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
    /// <summary>The edited folder name used by the delayed-selection probe.</summary>
    private const string StaleChosenName = "chosen";

    /// <summary>Checks that a delayed old selection does not replace a newer name edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyStaleFolderSelection()
    {
        var root = Directory.CreateTempSubdirectory("rpf-stale-selection-");
        try
        {
            var oldFolder = root.CreateSubdirectory("old").FullName;
            var intermediate = root.CreateSubdirectory("intermediate").FullName;
            var newFolder = root.CreateSubdirectory("new").FullName;
            var oldChild = Directory.CreateDirectory(Path.Combine(oldFolder, "old-child")).FullName;
            var newChild = Directory.CreateDirectory(Path.Combine(newFolder, StaleChosenName)).FullName;
            foreach (var via in new string?[] { null, intermediate })
            {
                var observation = RunOnGtkWorker(() => ExerciseStaleFolderSelection(oldFolder, newFolder, oldChild, newChild, via));
                await Assert.That(observation.Accepted).IsTrue();
                await Assert.That(observation.Before).IsEqualTo(StaleChosenName);
                await Assert.That(observation.After).IsEqualTo(StaleChosenName);
                await Assert.That(observation.Names).IsEquivalentTo([newChild]);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Injects a delayed old-selection notification into a real chooser after an edit.</summary>
    /// <param name="oldFolder">The original displayed folder.</param>
    /// <param name="newFolder">The folder shown after navigation.</param>
    /// <param name="oldChild">The previously selected item.</param>
    /// <param name="newChild">The new item entered by the user.</param>
    /// <param name="intermediate">An optional intermediate folder with no selection.</param>
    /// <returns>The acceptance and entry observations.</returns>
    private static (bool Accepted, string? Before, string? After, string[] Names) ExerciseStaleFolderSelection(
        string oldFolder,
        string newFolder,
        string oldChild,
        string newChild,
        string? intermediate)
    {
        const int SubmittedStage = 2;
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = oldFolder, AddToRecent = false });
        var state = Backend.GetField("_folderNameEntry", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var notify = state.GetType().GetMethod("ApplySelectionNotification", BindingFlags.NonPublic | BindingFlags.Instance)!;
        string? before = null;
        string? after = null;
        var stage = 0;
        var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            if (stage == 0 && CurrentFolder(window) == oldFolder && SelectChild(window, oldChild))
            {
                stage = 1;
                _ = NativeMethods.SetCurrentFolder(window, intermediate ?? newFolder);
            }
            else if (stage == 1 && intermediate is not null && CurrentFolder(window) == intermediate)
            {
                intermediate = null;
                _ = NativeMethods.SetCurrentFolder(window, newFolder);
            }
            else if (stage == 1 && CurrentFolder(window) == newFolder)
            {
                var entry = FindFolderNameEntry(window);
                _ = Call("SetEntryText", entry, Path.GetFileName(newChild));
                before = EntryText(entry);
                _ = notify.Invoke(state, [new List<string> { oldChild }, newFolder]);
                after = EntryText(entry);
                stage = SubmittedStage;
                ClickFolderSelect(window);
            }
        });
        var names = (string[])Backend.GetProperty("FileNames", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        return (accepted, before, after, names);
    }
}
