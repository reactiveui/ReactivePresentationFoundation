// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks discontiguous and range selection through mouse input on native rows.</summary>
    /// <param name="dataDirectory">The isolated recent-history directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderMouseMultiselect(string dataDirectory)
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-mouse-multiple-");
        try
        {
            foreach (var range in new[] { false, true })
            {
                foreach (var option in new[]
                {
                    (Record: true, Veto: false, Cancel: false), (Record: false, Veto: false, Cancel: false),
                    (Record: true, Veto: true, Cancel: false), (Record: true, Veto: false, Cancel: true),
                })
                {
                    var parent = root.CreateSubdirectory($"{range}-{option.Record}-{option.Veto}-{option.Cancel}");
                    await VerifyFolderMouseMultiselectCase(dataDirectory, parent, range, option);
                }
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks the selected native rows, accepted result and independent history.</summary>
    /// <param name="dataDirectory">The isolated recent-history directory.</param>
    /// <param name="parent">The directory containing native rows.</param>
    /// <param name="range">Whether Shift extends a range rather than Ctrl adding a row.</param>
    /// <param name="option">The acceptance and history options.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderMouseMultiselectCase(string dataDirectory, DirectoryInfo parent, bool range, (bool Record, bool Veto, bool Cancel) option)
    {
        var values = new List<string>();
        foreach (var name in new[] { "a 日本語 100%", "b middle", "c third" })
        {
            values.Add(parent.CreateSubdirectory(name).FullName);
        }

        var paths = values.ToArray();
        var expected = range ? paths : [paths[0], paths[^1]];
        var result = ExerciseFolderMouseMultiselect(parent.FullName, paths, range, option);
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
        await VerifyFolderMultiselectHistory(file, parent.FullName, paths, expected, option.Record && !option.Veto && !option.Cancel);
    }

    /// <summary>Clicks native rows and then explicitly accepts, vetoes or cancels the selection.</summary>
    /// <param name="parent">The initial directory.</param>
    /// <param name="paths">The three native rows.</param>
    /// <param name="range">Whether to extend selection with Shift.</param>
    /// <param name="option">The acceptance and history options.</param>
    /// <returns>The native input and transaction observations.</returns>
    private static (bool? Result, string[] Names, string[] Observed, int Events, bool Focused, bool Input, bool Selected) ExerciseFolderMouseMultiselect(
        string parent,
        string[] paths,
        bool range,
        (bool Record, bool Veto, bool Cancel) option)
    {
        var expected = range ? paths : [paths[0], paths[^1]];
        var dialog = new OpenFolderDialog { InitialDirectory = parent, FolderName = "previous", Multiselect = true, AddToRecent = option.Record };
        var events = 0;
        string[] observed = [];
        dialog.FolderOk += (_, args) =>
        {
            events++;
            observed = dialog.FolderNames;
            args.Cancel = option.Veto;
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
            if (events != 0 && option.Veto)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (stage == 0 && CurrentFolder(window) == parent)
            {
                input = SendFolderListRowClick(window, FindMultipleFileList(window), 0);
                if (input)
                {
                    stage = 1;
                }
            }
            else if (stage == 1 && CurrentFolder(window) == parent && SelectedNames(window).SequenceEqual([paths[0]], StringComparer.Ordinal))
            {
                focused = (nint)Call("GetStartupFocus", window)! == FindMultipleFileList(window);
                if (SendFolderListModifiedClick(window, FindMultipleFileList(window), range))
                {
                    stage = FileListNavigatingStage;
                }
            }
            else if (stage == FileListNavigatingStage && SelectedNames(window).Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal), StringComparer.Ordinal))
            {
                selected = events == 0 && CurrentFolder(window) == parent;
                SubmitMultipleSelection(window, option.Cancel);
                stage = FileListSubmittedStage;
            }
        });
        return (result, dialog.FolderNames, observed, events, focused, input, selected);
    }

    /// <summary>Adds the final row with Ctrl or extends a range with Shift.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="tree">The native file list.</param>
    /// <param name="range">Whether to use Shift rather than Ctrl.</param>
    /// <param name="finalRow">The zero-based row to add.</param>
    /// <returns>Whether all input transitions were sent.</returns>
    private static bool SendFolderListModifiedClick(nint window, nint tree, bool range, int finalRow = 2)
    {
        const nuint shift = 0xffe1;
        const nuint control = 0xffe3;
        var modifier = range ? shift : control;
        var down = SendChooserKey(window, modifier, pressed: true);
        var clicked = false;
        var up = false;
        try
        {
            clicked = down && SendFolderListRowClick(window, tree, finalRow);
        }
        finally
        {
            up = SendChooserKey(window, modifier, pressed: false);
        }

        return clicked && up;
    }
}
