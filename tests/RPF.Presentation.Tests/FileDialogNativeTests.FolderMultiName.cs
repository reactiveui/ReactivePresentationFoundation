// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The number of folders in the multi-name test directory.</summary>
    private const int MultiNameFolderCount = 2;

    /// <summary>The quoted two-folder entry.</summary>
    private const string MultiNameText = "\"child\" \"other folder\"";

    /// <summary>A Unix folder component containing a quote and a literal backslash.</summary>
    private const string EscapedFolderName = "quote\"and\\slash";

    /// <summary>A Unicode folder component with surrounding spaces.</summary>
    private const string SpacedFolderName = " spaced é ";

    /// <summary>Verifies selected and typed multiple folder names against the public dialog state.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyFolderMultiName(string root)
    {
        var directory = Directory.CreateDirectory(Path.Combine(root, "multi-name")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(directory, "child")).FullName;
        var other = Directory.CreateDirectory(Path.Combine(directory, "other folder")).FullName;
        var expected = new[] { child, other };
        var selected = ExerciseFolderMultiName(directory, selectAll: true, invalid: false, cancel: false);
        var reverse = ExerciseFolderMultiName(directory, selectAll: true, invalid: false, cancel: false, reverseSelection: true);
        var typed = ExerciseFolderMultiName(directory, selectAll: false, invalid: false, cancel: false);
        var invalid = ExerciseFolderMultiName(directory, selectAll: false, invalid: true, cancel: false);
        var cancelled = ExerciseFolderMultiName(directory, selectAll: false, invalid: false, cancel: true);
        var quotedSingle = ExerciseTypedFolderName(string.Empty, directory, "\"child\"", enter: false);
        var singleModeList = ExerciseTypedFolderName(string.Empty, directory, MultiNameText, enter: false);
        var singleModeMissing = ExerciseTypedFolderName(string.Empty, directory, "\"child\" \"missing folder\"", enter: false);
        var quotedPath = Directory.CreateDirectory(Path.Combine(directory, EscapedFolderName)).FullName;
        var escapedName = ExerciseTypedFolderName(string.Empty, directory, "\"quote\\\"and\\\\slash\"", enter: false);
        _ = Directory.CreateDirectory(Path.Combine(directory, MultiNameText));
        var collision = ExerciseFolderMultiName(directory, selectAll: false, invalid: false, cancel: false);
        var escaped = VerifyEscapedFolderMultiNames(root);

        await Assert.That(selected.Text).IsEqualTo(MultiNameText);
        await Assert.That(selected.Result).IsTrue();
        await Assert.That(selected.Names.Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal))).IsTrue();
        await Assert.That(selected.EventNames.Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal))).IsTrue();
        await Assert.That(selected.EventCount).IsEqualTo(1);
        await Assert.That(reverse.Text).IsEqualTo(MultiNameText);
        await Assert.That(reverse.Result).IsTrue();
        await Assert.That(reverse.MessageShown).IsFalse();
        await Assert.That(reverse.Names.SequenceEqual(expected)).IsTrue();
        await Assert.That(reverse.EventNames.SequenceEqual(expected)).IsTrue();
        await Assert.That(reverse.EventCount).IsEqualTo(1);
        await Assert.That(typed.Result).IsTrue();
        await Assert.That(typed.Names.SequenceEqual(expected)).IsTrue();
        await Assert.That(typed.EventNames.SequenceEqual(expected)).IsTrue();
        await Assert.That(typed.EventCount).IsEqualTo(1);
        await Assert.That(invalid.MessageShown).IsTrue();
        await Assert.That(invalid.Result).IsFalse();
        await Assert.That(invalid.EventCount).IsEqualTo(0);
        await Assert.That(invalid.Names.Length).IsEqualTo(0);
        await Assert.That(cancelled.Result).IsFalse();
        await Assert.That(cancelled.EventCount).IsEqualTo(0);
        await Assert.That(cancelled.Names.Length).IsEqualTo(0);
        await Assert.That(quotedSingle.Result).IsTrue();
        await Assert.That(quotedSingle.Name).IsEqualTo(child);
        await Assert.That(quotedSingle.Observed).IsEqualTo(child);
        await Assert.That(singleModeList.Result).IsTrue();
        await Assert.That(singleModeList.Name).IsEqualTo(child);
        await Assert.That(singleModeList.Observed).IsEqualTo(child);
        await Assert.That(singleModeMissing.Result).IsTrue();
        await Assert.That(singleModeMissing.Name).IsEqualTo(child);
        await Assert.That(escapedName.Result).IsTrue();
        await Assert.That(escapedName.Name).IsEqualTo(quotedPath);
        await Assert.That(collision.Result).IsTrue();
        await Assert.That(collision.Names.SequenceEqual(expected)).IsTrue();
        await escaped;
    }

    /// <summary>Checks selected and typed Unix folder names containing quotes, backslashes and whitespace.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyEscapedFolderMultiNames(string root)
    {
        var escapedDirectory = Directory.CreateDirectory(Path.Combine(root, "multi-name-escaped")).FullName;
        var escapedFirst = Directory.CreateDirectory(Path.Combine(escapedDirectory, EscapedFolderName)).FullName;
        var escapedSecond = Directory.CreateDirectory(Path.Combine(escapedDirectory, SpacedFolderName)).FullName;
        const string EscapedText = "\"quote\\\"and\\\\slash\" \" spaced é \"";
        const string EscapedTextReversed = "\" spaced é \" \"quote\\\"and\\\\slash\"";
        var escapedSelection = ExerciseFolderMultiName(escapedDirectory, selectAll: true, invalid: false, cancel: false);
        var escapedList = ExerciseFolderMultiName(escapedDirectory, selectAll: false, invalid: false, cancel: false, enteredText: EscapedText);
        await Assert.That(escapedSelection.Text is EscapedText or EscapedTextReversed).IsTrue();
        await Assert.That(escapedSelection.Result).IsTrue();
        await Assert.That(escapedSelection.Names.Order(StringComparer.Ordinal).SequenceEqual(new[] { escapedFirst, escapedSecond }.Order(StringComparer.Ordinal))).IsTrue();
        await Assert.That(escapedSelection.EventNames.Order(StringComparer.Ordinal).SequenceEqual(new[] { escapedFirst, escapedSecond }.Order(StringComparer.Ordinal))).IsTrue();
        await Assert.That(escapedSelection.SafeNames.Order(StringComparer.Ordinal).SequenceEqual(new[] { EscapedFolderName, SpacedFolderName }.Order(StringComparer.Ordinal))).IsTrue();
        await Assert.That(escapedSelection.EventSafeNames.Order(StringComparer.Ordinal).SequenceEqual(escapedSelection.SafeNames.Order(StringComparer.Ordinal))).IsTrue();
        await Assert.That(escapedSelection.EventCount).IsEqualTo(1);
        await Assert.That(escapedList.Result).IsTrue();
        await Assert.That(escapedList.Names.SequenceEqual([escapedFirst, escapedSecond])).IsTrue();
        await Assert.That(escapedList.EventNames.SequenceEqual([escapedFirst, escapedSecond])).IsTrue();
        await Assert.That(escapedList.SafeNames.SequenceEqual([EscapedFolderName, SpacedFolderName])).IsTrue();
        await Assert.That(escapedList.EventSafeNames.SequenceEqual(escapedList.SafeNames)).IsTrue();
        await Assert.That(escapedList.EventCount).IsEqualTo(1);
    }

    /// <summary>Runs only the escaped-name scenario with its own temporary directory.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyFocusedEscapedFolderNames()
    {
        var root = Directory.CreateTempSubdirectory("rpf-escaped-folder-names-");
        try
        {
            await VerifyEscapedFolderMultiNames(root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Drives a multiple folder selection or a manually typed quoted list.</summary>
    /// <param name="directory">The directory containing the two folders.</param>
    /// <param name="selectAll">Whether to select the folders in GTK.</param>
    /// <param name="invalid">Whether the typed list contains a missing folder.</param>
    /// <param name="cancel">Whether to cancel after typing.</param>
    /// <param name="reverseSelection">Whether to select the displayed rows in reverse order.</param>
    /// <param name="enteredText">An optional typed list replacing the standard test names.</param>
    /// <returns>The observed entry, result, and callback state.</returns>
    private static (bool? Result, string? Text, string[] Names, string[] EventNames, int EventCount, bool MessageShown, string[] SafeNames, string[] EventSafeNames) ExerciseFolderMultiName(
        string directory,
        bool selectAll,
        bool invalid,
        bool cancel,
        bool reverseSelection = false,
        string? enteredText = null)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = directory, Multiselect = true, AddToRecent = false };
        var eventNames = Array.Empty<string>();
        var eventSafeNames = Array.Empty<string>();
        var eventCount = 0;
        dialog.FolderOk += (_, _) =>
        {
            eventCount++;
            eventNames = dialog.FolderNames;
            eventSafeNames = dialog.SafeFolderNames;
        };
        string? text = null;
        var selected = false;
        var selectionStage = 0;
        var submitted = false;
        var messageShown = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message)
            {
                messageShown = true;
                NativeMethods.Respond(window, Okay);
                return;
            }

            if (messageShown)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (tick < SelectionTick || entry == 0 || CurrentFolder(window) != directory || submitted)
            {
                return;
            }

            if (selectAll)
            {
                if (reverseSelection ? !PrepareReverseSelection(window, directory, ref selectionStage) : !PrepareMultipleSelection(window, ref selected))
                {
                    return;
                }
            }
            else
            {
                _ = Call("SetEntryText", entry, invalid ? "\"child\" \"missing folder\"" : enteredText ?? MultiNameText);
            }

            text = EntryText(entry);
            submitted = true;
            SubmitMultiName(window, cancel);
        });
        return (result, text, dialog.FolderNames, eventNames, eventCount, messageShown, dialog.SafeFolderNames, eventSafeNames);
    }

    /// <summary>Submits or cancels the test chooser.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="cancel">Whether to cancel.</param>
    private static void SubmitMultiName(nint window, bool cancel)
    {
        if (cancel)
        {
            NativeMethods.Respond(window, Cancel);
        }
        else
        {
            ClickFolderSelect(window);
        }
    }

    /// <summary>Selects both folders and waits until GTK reports the selection.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="selected">Whether selection has been requested.</param>
    /// <returns>Whether both folders are selected.</returns>
    private static bool PrepareMultipleSelection(nint window, ref bool selected)
    {
        if (!selected)
        {
            NativeMethods.SelectAll(window);
            selected = true;
            return false;
        }

        return SelectedNames(window).Length == MultiNameFolderCount;
    }

    /// <summary>Selects the second folder before the first, waiting for each GTK update.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="directory">The directory containing the folders.</param>
    /// <param name="stage">The selection request stage.</param>
    /// <returns>Whether both folders are selected.</returns>
    private static bool PrepareReverseSelection(nint window, string directory, ref int stage)
    {
        const int bothRequested = 2;
        if (stage == 0)
        {
            if (SelectFileListRow(window, "1"))
            {
                stage = 1;
            }

            return false;
        }

        var names = SelectedNames(window);
        if (stage == 1 && names.Length == 1 && string.Equals(names[0], Path.Combine(directory, "other folder"), StringComparison.Ordinal))
        {
            if (SelectFileListRow(window, "0"))
            {
                stage = bothRequested;
            }

            return false;
        }

        return stage == bothRequested && names.Length == MultiNameFolderCount;
    }

    /// <summary>Selects one row in the actual GTK chooser file list.</summary>
    /// <param name="window">The chooser dialog.</param>
    /// <param name="row">The model row path.</param>
    /// <returns>Whether the list was loaded and the request was sent.</returns>
    private static bool SelectFileListRow(nint window, string row)
    {
        var chooserType = (nuint)Call("GetFileChooserWidgetType")!;
        var chooser = FindFolderNameEntry(window);
        while (chooser != 0 && NativeMethods.IsInstance(chooser, (nint)chooserType) == 0)
        {
            chooser = (nint)Call("GetStartupParent", chooser)!;
        }

        if (chooser == 0)
        {
            return false;
        }

        var tree = NativeMethods.GetChooserTemplateChild(chooser, chooserType, "browse_files_tree_view");
        var model = tree == 0 ? 0 : NativeMethods.RefreshTreeModel(tree);
        if (model == 0 || NativeMethods.CountTreeChildren(model, 0) != MultiNameFolderCount)
        {
            return false;
        }

        var path = NativeMethods.TreePath(row);
        try
        {
            NativeMethods.SelectTreePath(NativeMethods.TreeSelection(tree), path);
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }

        return true;
    }
}
