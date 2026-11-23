// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The manually entered name in the fresh-selection controls.</summary>
    private const string StaleControlTypedName = "typed";

    /// <summary>Identifies the selection notification being exercised.</summary>
    private enum FolderSelectionControl
    {
        /// <summary>A newly selected direct child.</summary>
        DirectChild,
        /// <summary>A different path outside the current folder.</summary>
        Unrelated,
        /// <summary>A search result outside the current folder.</summary>
        Search,
        /// <summary>A selection when GTK reports no current folder.</summary>
        NoCurrentFolder,
    }

    /// <summary>Checks that a pending stale selection leaves fresh selections available.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyStaleFolderSelectionControls()
    {
        var root = Directory.CreateTempSubdirectory("rpf-stale-controls-");
        try
        {
            var previous = root.CreateSubdirectory("previous");
            var current = root.CreateSubdirectory("current");
            var oldChild = previous.CreateSubdirectory("old-child").FullName;
            var freshChild = current.CreateSubdirectory("fresh-child").FullName;
            var unrelated = root.CreateSubdirectory("unrelated").FullName;
            foreach (var control in Enum.GetValues<FolderSelectionControl>())
            {
                var expected = control switch
                {
                    FolderSelectionControl.DirectChild => freshChild,
                    FolderSelectionControl.Unrelated => unrelated,
                    _ => oldChild,
                };
                var observation = RunOnGtkWorker(() => ObserveFolderSelectionControl(previous.FullName, current.FullName, oldChild, expected, control));
                await Assert.That(observation.Before).IsEqualTo(StaleControlTypedName);
                await Assert.That(observation.After).IsEqualTo(Path.GetFileName(expected));
            }

            var returned = RunOnGtkWorker(() => ObserveReturnedFolderSelection(previous.FullName, current.FullName, oldChild));
            await Assert.That(returned).IsEqualTo(Path.GetFileName(oldChild));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks a genuine selection of the remembered child after returning to its folder.</summary>
    /// <param name="previous">The folder entered initially and again after navigation.</param>
    /// <param name="other">The intermediate folder.</param>
    /// <param name="child">The child selected on each visit.</param>
    /// <returns>The displayed entry after selecting the child again.</returns>
    private static string? ObserveReturnedFolderSelection(string previous, string other, string child)
    {
        const int Returning = 2;
        const int Selecting = 3;
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = previous, AddToRecent = false });
        var stage = 0;
        string? text = null;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (stage == 0 && CurrentFolder(window) == previous && SelectChild(window, child) && EntryText(entry) == Path.GetFileName(child))
            {
                stage = 1;
                _ = NativeMethods.SetCurrentFolder(window, other);
            }
            else if (stage == 1 && CurrentFolder(window) == other)
            {
                stage = Returning;
                _ = NativeMethods.SetCurrentFolder(window, previous);
            }
            else if (stage == Returning && CurrentFolder(window) == previous)
            {
                _ = Call("SetEntryText", entry, StaleControlTypedName);
                stage = Selecting;
            }
            else if (stage == Selecting && SelectChild(window, child))
            {
                text = EntryText(entry);
                NativeMethods.Respond(window, Cancel);
            }
        });
        return text;
    }

    /// <summary>Observes one fresh selection in the native chooser after navigation and typing.</summary>
    /// <param name="previous">The previous displayed folder.</param>
    /// <param name="current">The new displayed folder.</param>
    /// <param name="oldChild">The previously selected path.</param>
    /// <param name="selected">The newly selected path.</param>
    /// <param name="control">The source of the new selection.</param>
    /// <returns>The name entry before and after the selection.</returns>
    private static (string? Before, string? After) ObserveFolderSelectionControl(
        string previous,
        string current,
        string oldChild,
        string selected,
        FolderSelectionControl control)
    {
        const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Instance;
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = previous, AddToRecent = false });
        var state = Backend.GetField("_folderNameEntry", Instance)!.GetValue(backend)!;
        var notify = state.GetType().GetMethod("ApplySelectionNotification", Instance)!;
        var findChooser = state.GetType().GetMethod("FindChooserWidget", Instance)!;
        string? before = null;
        string? after = null;
        var navigated = false;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (!navigated && CurrentFolder(window) == previous && SelectChild(window, oldChild) && EntryText(entry) == Path.GetFileName(oldChild))
            {
                navigated = NativeMethods.SetCurrentFolder(window, current) != 0;
                return;
            }

            if (!navigated || CurrentFolder(window) != current)
            {
                return;
            }

            if (before is null)
            {
                _ = Call("SetEntryText", entry, StaleControlTypedName);

                // Confirm the old selection is actually being filtered before testing the control.
                _ = notify.Invoke(state, [new List<string> { oldChild }, current]);
                before = EntryText(entry);
            }

            if (control == FolderSelectionControl.DirectChild)
            {
                if (!SelectChild(window, selected))
                {
                    return;
                }
            }
            else
            {
                if (control == FolderSelectionControl.Search)
                {
                    EnableChooserSearch(state, findChooser);
                }

                // GTK cannot select an unrelated path in the current browse list. Inject the
                // callback snapshot while keeping the dialog and its search mode native.
                _ = notify.Invoke(state, [new List<string> { selected }, control == FolderSelectionControl.NoCurrentFolder ? null : current]);
            }

            after = EntryText(entry);
            NativeMethods.Respond(window, Cancel);
        });
        return (before, after);
    }

    /// <summary>Enables native search on the embedded chooser.</summary>
    /// <param name="state">The folder-name entry state.</param>
    /// <param name="findChooser">The chooser lookup method.</param>
    private static void EnableChooserSearch(object state, MethodInfo findChooser)
    {
        var chooser = (nint)findChooser.Invoke(state, null)!;
        if (chooser == 0)
        {
            return;
        }

        NativeMethods.SetChooserSearchMode(chooser, "search-mode", 1, 0);
    }

    /// <summary>Declares the GTK operation used by the search-mode probe.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sets the boolean search-mode property on the GTK chooser.</summary>
        /// <param name="chooser">The native chooser widget.</param>
        /// <param name="property">The property name.</param>
        /// <param name="enabled">Whether search is enabled.</param>
        /// <param name="terminator">The zero terminator of the property list.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_set", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void SetChooserSearchMode(nint chooser, string property, int enabled, nint terminator);
    }
}
