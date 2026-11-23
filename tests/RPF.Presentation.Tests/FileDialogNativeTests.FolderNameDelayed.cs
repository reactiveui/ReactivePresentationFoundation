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
    /// <summary>The selected child folder name.</summary>
    private const string DelayedChosenName = "chosen";

    /// <summary>Checks delayed folder notifications after a new edit or selection.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyDelayedFolderNameEvents(string root)
    {
        var oldFolder = Directory.CreateDirectory(Path.Combine(root, "old-navigation")).FullName;
        var folder = Directory.CreateDirectory(Path.Combine(root, "new-navigation")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, DelayedChosenName)).FullName;
        var edited = RunOnGtkWorker(() => ExerciseDelayedFolderNameEvent(oldFolder, folder, child, select: false));
        var selected = RunOnGtkWorker(() => ExerciseDelayedFolderNameEvent(oldFolder, folder, child, select: true));
        var equivalentFolder = RunOnGtkWorker(() => ExerciseDelayedFolderNameEvent($"{folder}//", folder, child, select: false, equivalent: true));
        foreach (var observation in new[] { edited, selected, equivalentFolder })
        {
            await Assert.That(observation.Accepted).IsTrue();
            await Assert.That(observation.Before).IsEqualTo(DelayedChosenName);
            await Assert.That(observation.After).IsEqualTo(DelayedChosenName);
            await Assert.That(observation.Names).IsEquivalentTo(new[] { child });
        }
    }

    /// <summary>Delivers a delayed folder callback after a real entry edit or selection.</summary>
    /// <param name="oldFolder">The previous observed folder.</param>
    /// <param name="folder">The current native folder.</param>
    /// <param name="child">The existing child to submit.</param>
    /// <param name="select">Whether to select the child instead of editing its name.</param>
    /// <param name="equivalent">Whether to inject an equivalent folder spelling after the edit.</param>
    /// <returns>The entry and accepted selection observations.</returns>
    private static (bool Accepted, string? Before, string? After, string[] Names) ExerciseDelayedFolderNameEvent(
        string oldFolder,
        string folder,
        string child,
        bool select,
        bool equivalent = false)
    {
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false });
        var nameEntry = Backend.GetField("_folderNameEntry", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var type = nameEntry.GetType();
        var currentFolder = type.GetField("_currentFolder", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var selectionChanged = type.GetMethod("OnSelectionChanged", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var folderChanged = type.GetMethod("OnFolderChanged", BindingFlags.NonPublic | BindingFlags.Instance)!;
        string? before = null;
        string? after = null;
        var submitted = false;
        var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (submitted || tick < SelectionTick || entry == 0 || CurrentFolder(window) != folder || (select && !SelectChild(window, child)))
            {
                return;
            }

            if (select && CurrentFolder(window) != folder)
            {
                throw new InvalidOperationException("The selection probe navigated instead of selecting a child.");
            }

            currentFolder.SetValue(nameEntry, oldFolder);
            if (select)
            {
                _ = selectionChanged.Invoke(nameEntry, [FileChooser(window), (nint)0]);
            }
            else
            {
                _ = Call("SetEntryText", entry, Path.GetFileName(child));
            }

            before = EntryText(entry);
            if (equivalent)
            {
                currentFolder.SetValue(nameEntry, oldFolder);
            }

            _ = folderChanged.Invoke(nameEntry, [FileChooser(window), (nint)0]);
            after = EntryText(entry);
            submitted = true;
            ClickFolderSelect(window);
        });
        var names = (string[])Backend.GetProperty("FileNames", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        return (accepted, before, after, names);
    }
}
