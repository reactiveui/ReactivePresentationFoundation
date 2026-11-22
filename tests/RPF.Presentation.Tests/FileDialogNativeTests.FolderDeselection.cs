// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Scales the existing two-click bound for three independently calibrated pointer gestures.</summary>
    private const int DeselectionMaximumTicks = MaximumTicks * 3 / 2;

    /// <summary>Checks Ctrl-click removal from a proven native multiple selection.</summary>
    /// <param name="dataDirectory">The isolated recent-history directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderDeselection(string dataDirectory)
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-deselection-");
        try
        {
            foreach (var removeFirst in new[] { false, true })
            {
                foreach (var option in new[]
                {
                    (Record: true, Veto: false, Cancel: false), (Record: false, Veto: false, Cancel: false),
                    (Record: true, Veto: true, Cancel: false), (Record: true, Veto: false, Cancel: true),
                })
                {
                    var parent = root.CreateSubdirectory($"{removeFirst}-{option.Record}-{option.Veto}-{option.Cancel}");
                    await VerifyFolderDeselectionCase(dataDirectory, parent, removeFirst, option);
                    var emptyParent = root.CreateSubdirectory($"{removeFirst}-{option.Record}-{option.Veto}-{option.Cancel}-remove-all");
                    await VerifyFolderDeselectionCase(dataDirectory, emptyParent, removeFirst, option, removeAll: true);
                }
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks removed paths never reach acceptance or recent history.</summary>
    /// <param name="dataDirectory">The isolated history directory.</param>
    /// <param name="parent">The directory containing native rows.</param>
    /// <param name="removeFirst">Whether to deselect the first rather than last row.</param>
    /// <param name="option">Acceptance and history options.</param>
    /// <param name="removeAll">Whether to remove the remaining row too.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderDeselectionCase(string dataDirectory, DirectoryInfo parent, bool removeFirst, (bool Record, bool Veto, bool Cancel) option, bool removeAll = false)
    {
        const int lastRow = 2;
        var paths = new List<string>();
        foreach (var name in new[] { "a 日本語 100%", "b unselected", "c third" })
        {
            paths.Add(parent.CreateSubdirectory(name).FullName);
        }

        var retainedIndex = removeFirst ? lastRow : 0;
        var expected = new[] { paths[retainedIndex] };
        var driver = new DeselectionDriver(parent.FullName, paths.ToArray(), removeFirst, option, removeAll);
        var result = Drive(() => driver.Dialog.ShowDialog(), driver.Step, DeselectionMaximumTicks + EmptyToggleDelayTicks);
        await Assert.That(driver.Focused).IsTrue();
        await Assert.That(driver.Input).IsTrue();
        await Assert.That(driver.MultipleObserved).IsTrue();
        await Assert.That(driver.RemovalObserved).IsTrue();
        await Assert.That(driver.EmptyObserved).IsEqualTo(removeAll);
        await VerifyDeselectionEntry(driver.EmptyEntry, paths[retainedIndex], removeAll);
        await Assert.That(result).IsEqualTo(!option.Veto && !option.Cancel);
        await Assert.That(driver.Events).IsEqualTo(option.Cancel ? 0 : 1);
        await Assert.That(driver.Dialog.FolderNames).IsEquivalentTo(option.Veto || option.Cancel ? ["previous"] : expected);
        await Assert.That(driver.Observed).IsEquivalentTo(option.Cancel ? [] : expected);
        var file = Path.Combine(dataDirectory, "recently-used.xbel");
        _ = WaitForRecentItem(NativeMethods.DefaultRecentManager(), new Uri(Path.Combine(parent.FullName, "absent")).AbsoluteUri, expectItem: false);
        _ = ObservePersistedBookmarks(file);
        await VerifyFolderMultiselectHistory(file, parent.FullName, paths.ToArray(), expected, option.Record && !option.Veto && !option.Cancel);
    }

    /// <summary>Checks the retained text only when all rows were removed.</summary>
    /// <param name="entry">The observed entry.</param>
    /// <param name="retained">The final selected path.</param>
    /// <param name="removeAll">Whether the empty state was observed.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyDeselectionEntry(string? entry, string retained, bool removeAll) =>
        await Assert.That(entry).IsEqualTo(removeAll ? Path.GetFileName(retained) : null);

    /// <summary>Checks native selection membership without relying on native list order.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="expected">The exact selected paths.</param>
    /// <returns>Whether the native selection contains exactly the paths.</returns>
    private static bool SelectionEquals(nint window, string[] expected) =>
        SelectedNames(window).Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal), StringComparer.Ordinal);

    /// <summary>Reads the native folder-name entry after deselection.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <returns>The visible text.</returns>
    private static string? ReadEmptyEntry(nint window)
    {
        var entry = FindFolderNameEntry(window);
        if (entry == 0)
        {
            throw new InvalidOperationException("The folder-name entry is unavailable after deselection.");
        }

        return Marshal.PtrToStringUTF8((nint)Call("GetEntryText", entry)!);
    }

    /// <summary>Toggles one row with Ctrl without a programmatic selection substitute.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="tree">The native file list.</param>
    /// <param name="row">The row to toggle.</param>
    /// <returns>Whether the complete gesture was submitted.</returns>
    private static bool SendDeselectionClick(nint window, nint tree, int row)
    {
        const nuint control = 0xffe3;
        var down = SendChooserKey(window, control, pressed: true);
        var clicked = false;
        var up = false;
        try
        {
            clicked = down && SendFolderListRowClick(window, tree, row);
        }
        finally
        {
            up = SendChooserKey(window, control, pressed: false);
        }

        return clicked && up;
    }

    /// <summary>Holds a native selection transaction while real pointer events are processed.</summary>
    private sealed class DeselectionDriver
    {
        /// <summary>The final native row index.</summary>
        private const int LastRow = 2;

        /// <summary>The stage after adding the second row.</summary>
        private const int PairStage = 2;

        /// <summary>The stage after removing the original row.</summary>
        private const int RemovedStage = 3;

        /// <summary>The stage after explicit submission.</summary>
        private const int SubmittedStage = 4;

        /// <summary>The stage waiting for the final row to be removed.</summary>
        private const int EmptyStage = 5;

        /// <summary>The stage waiting for GTK to report an empty selection.</summary>
        private const int AwaitingEmptyStage = 6;

        /// <summary>The directory which must remain current throughout the gestures.</summary>
        private readonly string _parent;

        /// <summary>The sorted three-row paths.</summary>
        private readonly string[] _paths;

        /// <summary>The row selected first and removed last.</summary>
        private readonly int _removed;

        /// <summary>The row retained after deselection.</summary>
        private readonly int _retained;

        /// <summary>Whether FolderOk rejects selection.</summary>
        private readonly bool _veto;

        /// <summary>Whether cancellation replaces submission.</summary>
        private readonly bool _cancel;

        /// <summary>Whether the final selected row is also removed.</summary>
        private readonly bool _removeAll;

        /// <summary>The pointer transaction stage.</summary>
        private int _stage;

        /// <summary>The tick when the single remaining row was observed.</summary>
        private int _singleTick;

        /// <summary>Initializes a new instance of the <see cref="DeselectionDriver"/> class.</summary>
        /// <param name="parent">The current directory.</param>
        /// <param name="paths">The three sorted rows.</param>
        /// <param name="removeFirst">Whether the first row is removed.</param>
        /// <param name="option">Acceptance and history options.</param>
        /// <param name="removeAll">Whether the remaining row is removed.</param>
        internal DeselectionDriver(string parent, string[] paths, bool removeFirst, (bool Record, bool Veto, bool Cancel) option, bool removeAll)
        {
            _parent = parent;
            _paths = paths;
            _removed = removeFirst ? 0 : LastRow;
            _retained = removeFirst ? LastRow : 0;
            _veto = option.Veto;
            _cancel = option.Cancel;
            _removeAll = removeAll;
            Dialog = new() { InitialDirectory = parent, FolderName = "previous", Multiselect = true, AddToRecent = option.Record };
            Dialog.FolderOk += OnFolderOk;
        }

        /// <summary>Gets the public dialog under test.</summary>
        internal OpenFolderDialog Dialog { get; }

        /// <summary>Gets whether native file-list focus was witnessed.</summary>
        internal bool Focused { get; private set; }

        /// <summary>Gets whether each required input transition was submitted.</summary>
        internal bool Input { get; private set; }

        /// <summary>Gets whether both discontiguous native rows were selected.</summary>
        internal bool MultipleObserved { get; private set; }

        /// <summary>Gets whether the remaining native row was witnessed before acceptance.</summary>
        internal bool RemovalObserved { get; private set; }

        /// <summary>Gets whether the native selection became empty.</summary>
        internal bool EmptyObserved { get; private set; }

        /// <summary>Gets the retained entry text after removing the final row.</summary>
        internal string? EmptyEntry { get; private set; }

        /// <summary>Gets the acceptance event count.</summary>
        internal int Events { get; private set; }

        /// <summary>Gets the selection observed inside the acceptance event.</summary>
        internal string[] Observed { get; private set; } = [];

        /// <summary>Advances only after GTK has processed the preceding gesture.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="message">Whether a message window is active.</param>
        /// <param name="tick">The bounded automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            if (tick == DeselectionMaximumTicks + EmptyToggleDelayTicks - 1)
            {
                var selected = string.Join(';', SelectedNames(window));
                throw new InvalidOperationException($"Deselection stage={_stage}, focused={Focused}, input={Input}, folder={CurrentFolder(window)}, selected={selected}");
            }

            if (Events != 0 && _veto)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (CurrentFolder(window) != _parent || Events != 0)
            {
                return;
            }

            AdvanceGesture(window, tick);
        }

        /// <summary>Submits one gesture only after its native precondition has been witnessed.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="tick">The current automation tick.</param>
        private void AdvanceGesture(nint window, int tick)
        {
            if (_stage == 0)
            {
                StartSelection(window);
                return;
            }

            var tree = FindMultipleFileList(window);
            if (_stage >= RemovedStage)
            {
                AdvanceRemoval(window, tree, tick);
                return;
            }

            if (_stage == 1 && SelectionEquals(window, [_paths[_removed]]))
            {
                Focused = (nint)Call("GetStartupFocus", window)! == tree;
                if (SendDeselectionClick(window, tree, _retained))
                {
                    _stage = PairStage;
                }
            }
            else if (_stage == PairStage && SelectionEquals(window, [_paths[_removed], _paths[_retained]]))
            {
                MultipleObserved = true;
                if (SendDeselectionClick(window, tree, _removed))
                {
                    _stage = RemovedStage;
                }
            }
        }

        /// <summary>Handles the remaining row and optional empty selection.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="tree">The native file list.</param>
        /// <param name="tick">The current automation tick.</param>
        private void AdvanceRemoval(nint window, nint tree, int tick)
        {
            if (_stage == RemovedStage && SelectionEquals(window, [_paths[_retained]]))
            {
                RemovalObserved = true;
                if (_removeAll)
                {
                    _singleTick = tick;
                    _stage = EmptyStage;
                    return;
                }

                SubmitMultipleSelection(window, _cancel);
                _stage = SubmittedStage;
            }
            else if (_stage == EmptyStage && tick - _singleTick >= EmptyToggleDelayTicks && SendDeselectionClick(window, tree, _retained))
            {
                _stage = AwaitingEmptyStage;
            }
            else if (_stage == AwaitingEmptyStage && tree != 0 && NativeMethods.CountSelectedTreeRows(NativeMethods.TreeSelection(tree)) == 0)
            {
                EmptyEntry = ReadEmptyEntry(window);
                EmptyObserved = true;
                SubmitMultipleSelection(window, _cancel);
                _stage = SubmittedStage;
            }
        }

        /// <summary>Starts the first native pointer selection when the list is available.</summary>
        /// <param name="window">The GTK chooser.</param>
        private void StartSelection(nint window)
        {
            if (!SendFolderListRowClick(window, FindMultipleFileList(window), _removed))
            {
                return;
            }

            Input = true;
            _stage = 1;
        }

        /// <summary>Snapshots the tentative public selection before optionally rejecting it.</summary>
        /// <param name="sender">The dialog.</param>
        /// <param name="args">The cancellable acceptance event.</param>
        private void OnFolderOk(object? sender, CancelEventArgs args)
        {
            Events++;
            Observed = Dialog.FolderNames;
            args.Cancel = _veto;
        }
    }
}
