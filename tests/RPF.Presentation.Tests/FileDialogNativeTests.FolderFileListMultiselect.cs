// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The number of folders in a range selection.</summary>
    private const int MultipleRangeCount = 2;

    /// <summary>Checks range and select-all keyboard selection in the native file list.</summary>
    /// <param name="dataDirectory">The isolated recent database directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderFileListMultiselect(string dataDirectory)
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-list-multiple-");
        try
        {
            foreach (var all in new[] { false, true })
            {
                foreach (var option in new[]
                {
                    (Record: true, Veto: false, Cancel: false), (Record: false, Veto: false, Cancel: false),
                    (Record: true, Veto: true, Cancel: false), (Record: true, Veto: false, Cancel: true),
                })
                {
                    var parent = root.CreateSubdirectory($"{all}-{option.Record}-{option.Veto}-{option.Cancel}");
                    await VerifyFolderFileListMultiselectCase(dataDirectory, parent, all, option);
                }
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks one native multiselection transaction and its persisted history.</summary>
    /// <param name="dataDirectory">The isolated history directory.</param>
    /// <param name="parent">The initial folder.</param>
    /// <param name="all">Whether to select all rows.</param>
    /// <param name="option">The history and acceptance options.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderFileListMultiselectCase(string dataDirectory, DirectoryInfo parent, bool all, (bool Record, bool Veto, bool Cancel) option)
    {
        var paths = new List<string>();
        foreach (var name in new[] { "a 日本語 100%", "b second", "c unselected" })
        {
            paths.Add(parent.CreateSubdirectory(name).FullName);
        }

        var values = paths.ToArray();
        var expected = all ? values : values[..MultipleRangeCount];
        var result = ExerciseFolderFileListMultiselect(parent.FullName, values, all, option.Record, option.Veto, option.Cancel);
        await Assert.That(result.Focused).IsTrue();
        await Assert.That(result.Input).IsTrue();
        await Assert.That(result.Selected).IsTrue();
        await Assert.That(result.Result).IsEqualTo(!option.Veto && !option.Cancel);
        await Assert.That(result.Events).IsEqualTo(option.Cancel ? 0 : 1);
        await Assert.That(result.Names).IsEquivalentTo(option.Veto || option.Cancel ? ["previous"] : expected);
        await Assert.That(result.Observed).IsEquivalentTo(option.Cancel ? [] : expected);
        var file = Path.Combine(dataDirectory, "recently-used.xbel");
        _ = WaitForRecentItem(NativeMethods.DefaultRecentManager(), new Uri(Path.Combine(parent.FullName, "absent")).AbsoluteUri, expectItem: false);
        _ = ObservePersistedBookmarks(file);
        await VerifyFolderMultiselectHistory(file, parent.FullName, values, expected, option.Record && !option.Veto && !option.Cancel);
    }

    /// <summary>Checks exactly which selections entered recent history.</summary>
    /// <param name="file">The persisted XBEL file.</param>
    /// <param name="parent">The parent directory.</param>
    /// <param name="values">All native rows.</param>
    /// <param name="expected">The selected rows.</param>
    /// <param name="record">Whether the selection was accepted and recorded.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderMultiselectHistory(string file, string parent, string[] values, string[] expected, bool record)
    {
        foreach (var path in values)
        {
            var count = record && expected.Contains(path, StringComparer.Ordinal) ? "1" : null;
            await Assert.That(RecentApplicationCount(file, new Uri(path).AbsoluteUri)).IsEqualTo(count);
        }

        await Assert.That(RecentApplicationCount(file, new Uri(parent).AbsoluteUri)).IsNull();
    }

    /// <summary>Selects multiple native rows before explicit acceptance, veto or cancellation.</summary>
    /// <param name="parent">The initial directory.</param>
    /// <param name="paths">The three sorted child directories.</param>
    /// <param name="all">Whether to use select-all rather than a two-row range.</param>
    /// <param name="record">Whether accepted folders enter recent history.</param>
    /// <param name="veto">Whether the event rejects the selection.</param>
    /// <param name="cancel">Whether to cancel before acceptance.</param>
    /// <returns>The observed dialog and native input state.</returns>
    private static (bool? Result, string[] Names, string[] Observed, int Events, bool Focused, bool Input, bool Selected) ExerciseFolderFileListMultiselect(
        string parent,
        string[] paths,
        bool all,
        bool record,
        bool veto,
        bool cancel)
    {
        var expected = all ? paths : paths[..MultipleRangeCount];
        var dialog = new OpenFolderDialog { InitialDirectory = parent, FolderName = "previous", Multiselect = true, AddToRecent = record };
        var events = 0;
        string[] observed = [];
        dialog.FolderOk += (_, args) =>
        {
            events++;
            observed = dialog.FolderNames;
            args.Cancel = veto;
        };
        var stage = 0;
        var focused = false;
        var input = false;
        var selected = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            CheckMultipleInputTimeout(window, tick, stage, focused, input);
            if (events != 0 && veto)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (stage == 0 && CurrentFolder(window) == parent)
            {
                (focused, input) = BeginFileListSelection(window, FindMultipleFileList(window));
                if (focused && input)
                {
                    input &= SendFileListToggleKey(window);
                    stage = 1;
                }
            }
            else if (stage == 1 && CurrentFolder(window) == parent && SelectedNames(window).SequenceEqual([paths[0]], StringComparer.Ordinal))
            {
                input &= SendFileListMultipleKeys(window, all);
                stage = FileListNavigatingStage;
            }
            else if (stage == FileListNavigatingStage && SelectedNames(window).Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal), StringComparer.Ordinal))
            {
                selected = events == 0 && CurrentFolder(window) == parent;
                SubmitMultipleSelection(window, cancel);
                stage = FileListSubmittedStage;
            }
        });
        return (result, dialog.FolderNames, observed, events, focused, input, selected);
    }

    /// <summary>Accepts or cancels the observed native multi-selection.</summary>
    /// <param name="window">The native dialog.</param>
    /// <param name="cancel">Whether to cancel before an acceptance event.</param>
    private static void SubmitMultipleSelection(nint window, bool cancel)
    {
        if (cancel)
        {
            NativeMethods.Respond(window, Cancel);
            return;
        }

        ClickFolderSelect(window);
    }

    /// <summary>Reports a failed native input stage before the common timeout.</summary>
    /// <param name="window">The dialog.</param>
    /// <param name="tick">The automation tick.</param>
    /// <param name="stage">The current stage.</param>
    /// <param name="focused">Whether list focus was observed.</param>
    /// <param name="input">Whether input was submitted.</param>
    private static void CheckMultipleInputTimeout(nint window, int tick, int stage, bool focused, bool input)
    {
        if (tick != MaximumTicks - 1)
        {
            return;
        }

        var tree = FindMultipleFileList(window);
        var selection = tree == 0 ? 0 : NativeMethods.TreeSelection(tree);
        var mode = selection == 0 ? -1 : NativeMethods.MultipleSelectionMode(selection);
        var count = selection == 0 ? -1 : NativeMethods.CountSelectedTreeRows(selection);
        throw new InvalidOperationException($"Multi-selection stage={stage}, focused={focused}, input={input}, mode={mode}, count={count}, folder={CurrentFolder(window)}");
    }

    /// <summary>Gets the loaded native file list with the expected number of rows.</summary>
    /// <param name="window">The dialog.</param>
    /// <param name="expectedRows">The expected number of loaded rows.</param>
    /// <returns>The borrowed tree view, or zero before loading.</returns>
    private static nint FindMultipleFileList(nint window, int expectedRows = 3)
    {
        var type = (nuint)Call("GetFileChooserWidgetType")!;
        var tree = NativeMethods.GetChooserTemplateChild(FileChooser(window), type, "browse_files_tree_view");
        var model = tree == 0 ? 0 : NativeMethods.RefreshTreeModel(tree);
        return model != 0 && NativeMethods.CountTreeChildren(model, 0) == expectedRows ? tree : 0;
    }

    /// <summary>Sends a range extension or select-all chord to the focused GTK file list.</summary>
    /// <param name="window">The native dialog.</param>
    /// <param name="all">Whether to select all rows.</param>
    /// <returns>Whether every XTest transition was submitted.</returns>
    private static bool SendFileListMultipleKeys(nint window, bool all)
    {
        const nuint shift = 0xffe1;
        const nuint control = 0xffe3;
        const nuint down = 0xff54;
        const nuint letterA = 0x61;
        var modifier = all ? control : shift;
        var pressed = SendChooserKey(window, modifier, pressed: true);
        var sent = false;
        var released = false;
        try
        {
            sent = pressed && SendChooserKey(window, all ? letterA : down);
        }
        finally
        {
            released = SendChooserKey(window, modifier, pressed: false);
        }

        return sent && released;
    }

    /// <summary>Toggles the cursor row without activating the selected folder.</summary>
    /// <param name="window">The native dialog.</param>
    /// <returns>Whether every XTest transition was submitted.</returns>
    private static bool SendFileListToggleKey(nint window)
    {
        const nuint control = 0xffe3;
        const nuint space = 0x20;
        var pressed = SendChooserKey(window, control, pressed: true);
        var sent = false;
        var released = false;
        try
        {
            sent = pressed && SendChooserKey(window, space);
        }
        finally
        {
            released = SendChooserKey(window, control, pressed: false);
        }

        return sent && released;
    }

    /// <summary>Provides native multi-selection observations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the tree selection's native mode.</summary>
        /// <param name="selection">The tree selection.</param>
        /// <returns>The GtkSelectionMode value.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_selection_get_mode")]
        internal static partial int MultipleSelectionMode(nint selection);
    }
}
