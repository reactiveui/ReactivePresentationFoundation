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
    /// <summary>Separates same-row clicks beyond GTK's ordinary double-click interval.</summary>
    private const int EmptyToggleDelayTicks = 12;

    /// <summary>Includes the explicit same-row separation in the two-calibration bound.</summary>
    private const int EmptySelectionMaximumTicks = MaximumTicks + EmptyToggleDelayTicks;

    /// <summary>Checks the retained name after Ctrl-click removes the final selected native row.</summary>
    /// <param name="dataDirectory">The isolated recent-history directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderEmptySelection(string dataDirectory)
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-empty-selection-");
        try
        {
            foreach (var option in new[]
            {
                (Record: true, Veto: false, Cancel: false), (Record: false, Veto: false, Cancel: false),
                (Record: true, Veto: true, Cancel: false), (Record: true, Veto: false, Cancel: true),
            })
            {
                var parent = root.CreateSubdirectory($"{option.Record}-{option.Veto}-{option.Cancel}");
                await VerifyFolderEmptySelectionCase(dataDirectory, parent, option);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks raw empty selection independently from the chooser's current-folder placeholder.</summary>
    /// <param name="dataDirectory">The history directory.</param>
    /// <param name="parent">The native browse directory.</param>
    /// <param name="option">The transaction options.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderEmptySelectionCase(string dataDirectory, DirectoryInfo parent, (bool Record, bool Veto, bool Cancel) option)
    {
        var paths = new List<string>();
        foreach (var name in new[] { "a 日本語 100%", "b unselected", "c third" })
        {
            paths.Add(parent.CreateSubdirectory(name).FullName);
        }

        var driver = new EmptySelectionDriver(parent.FullName, paths[0], option);
        var result = Drive(() => driver.Dialog.ShowDialog(), driver.Step, EmptySelectionMaximumTicks);
        await Assert.That(driver.Focused).IsTrue();
        await Assert.That(driver.Input).IsTrue();
        await Assert.That(driver.SelectionObserved).IsTrue();
        await Assert.That(driver.EmptyObserved).IsTrue();
        await Assert.That(driver.EmptyEntry).IsEqualTo(Path.GetFileName(paths[0]));
        await Assert.That(driver.EmptyNativeNames.Length == 0 || driver.EmptyNativeNames.SequenceEqual([parent.FullName], StringComparer.Ordinal)).IsTrue();
        await Assert.That(result).IsEqualTo(!option.Veto && !option.Cancel);
        await Assert.That(driver.Events).IsEqualTo(option.Cancel ? 0 : 1);
        string[] expected = [paths[0]];
        await Assert.That(driver.Dialog.FolderNames).IsEquivalentTo(option.Veto || option.Cancel ? ["previous"] : expected);
        await Assert.That(driver.Observed).IsEquivalentTo(option.Cancel ? [] : expected);
        var file = Path.Combine(dataDirectory, "recently-used.xbel");
        _ = WaitForRecentItem(NativeMethods.DefaultRecentManager(), new Uri(Path.Combine(parent.FullName, "absent")).AbsoluteUri, expectItem: false);
        _ = ObservePersistedBookmarks(file);
        await VerifyFolderMultiselectHistory(file, parent.FullName, paths.ToArray(), expected, option.Record && !option.Veto && !option.Cancel);
    }

    /// <summary>Observes a final-row toggle while preserving the visible folder name.</summary>
    private sealed class EmptySelectionDriver
    {
        /// <summary>The stage that waits before the second click.</summary>
        private const int ToggleStage = 2;

        /// <summary>The native browse directory.</summary>
        private readonly string _parent;

        /// <summary>The child selected and then deselected.</summary>
        private readonly string _child;

        /// <summary>Whether FolderOk rejects the tentative name.</summary>
        private readonly bool _veto;

        /// <summary>Whether cancellation replaces explicit selection.</summary>
        private readonly bool _cancel;

        /// <summary>Whether keyboard input clears the retained name before submission.</summary>
        private readonly bool _clearName;

        /// <summary>The current gesture stage.</summary>
        private int _stage;

        /// <summary>The first native selection observation tick.</summary>
        private int _selectedTick;

        /// <summary>Initializes a new instance of the <see cref="EmptySelectionDriver"/> class.</summary>
        /// <param name="parent">The browse directory.</param>
        /// <param name="child">The child to toggle.</param>
        /// <param name="option">The transaction options.</param>
        /// <param name="clearName">Whether to clear the retained name through keyboard input.</param>
        internal EmptySelectionDriver(string parent, string child, (bool Record, bool Veto, bool Cancel) option, bool clearName = false)
        {
            _parent = parent;
            _child = child;
            _veto = option.Veto;
            _cancel = option.Cancel;
            _clearName = clearName;
            Dialog = new() { InitialDirectory = parent, FolderName = "previous", Multiselect = true, AddToRecent = option.Record };
            Dialog.FolderOk += OnFolderOk;
        }

        /// <summary>Gets the dialog under test.</summary>
        internal OpenFolderDialog Dialog { get; }

        /// <summary>Gets whether native list focus was observed.</summary>
        internal bool Focused { get; private set; }

        /// <summary>Gets whether pointer input was submitted.</summary>
        internal bool Input { get; private set; }

        /// <summary>Gets whether the exact native child selection was observed.</summary>
        internal bool SelectionObserved { get; private set; }

        /// <summary>Gets whether the raw GTK selection became empty.</summary>
        internal bool EmptyObserved { get; private set; }

        /// <summary>Gets whether the focused entry received all clearing key transitions.</summary>
        internal bool ClearInput { get; private set; }

        /// <summary>Gets whether the edited empty entry and raw empty list were witnessed.</summary>
        internal bool ClearObserved { get; private set; }

        /// <summary>Gets the visible name retained after deselection.</summary>
        internal string? EmptyEntry { get; private set; }

        /// <summary>Gets the chooser's filename view after the raw list became empty.</summary>
        internal string[] EmptyNativeNames { get; private set; } = [];

        /// <summary>Gets the acceptance event count.</summary>
        internal int Events { get; private set; }

        /// <summary>Gets the tentative public selection.</summary>
        internal string[] Observed { get; private set; } = [];

        /// <summary>Advances after GTK has processed the previous native input.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="message">Whether a message dialog is active.</param>
        /// <param name="tick">The bounded automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            if (tick == EmptySelectionMaximumTicks - 1)
            {
                var selected = string.Join(';', SelectedNames(window));
                throw new InvalidOperationException($"Empty selection stage={_stage}, focused={Focused}, input={Input}, selected={selected}");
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

        /// <summary>Drives a click, a delayed Ctrl-click and explicit submission.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="tick">The current automation tick.</param>
        private void AdvanceGesture(nint window, int tick)
        {
            const int submittedStage = 4;
            var tree = FindMultipleFileList(window);
            if (_stage == 0)
            {
                StartSelection(window, tree);
                return;
            }

            if (_stage == submittedStage && _clearName && !ClearObserved)
            {
                SubmitClearedEntry(window, tree);
                return;
            }

            AdvanceSelectedGesture(window, tree, tick);
        }

        /// <summary>Toggles an observed selection and waits for the raw empty state.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="tree">The native file list.</param>
        /// <param name="tick">The current automation tick.</param>
        private void AdvanceSelectedGesture(nint window, nint tree, int tick)
        {
            const int emptyStage = 3;
            const int submittedStage = 4;
            if (_stage == 1 && SelectionEquals(window, [_child]))
            {
                Focused = (nint)Call("GetStartupFocus", window)! == tree;
                SelectionObserved = tree != 0 && NativeMethods.CountSelectedTreeRows(NativeMethods.TreeSelection(tree)) == 1;
                _selectedTick = tick;
                _stage = ToggleStage;
            }
            else if (_stage == ToggleStage && tick - _selectedTick >= EmptyToggleDelayTicks && SendDeselectionClick(window, tree, 0))
            {
                _stage = emptyStage;
            }
            else if (_stage == emptyStage && tree != 0 && NativeMethods.CountSelectedTreeRows(NativeMethods.TreeSelection(tree)) == 0)
            {
                ObserveEmptySelection(window);
                _stage = submittedStage;
            }
        }

        /// <summary>Starts a pointer selection once the native row is available.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="tree">The native list.</param>
        private void StartSelection(nint window, nint tree)
        {
            if (!SendFolderListRowClick(window, tree, 0))
            {
                return;
            }

            Input = true;
            _stage = 1;
        }

        /// <summary>Snapshots the raw empty state before submitting its retained name.</summary>
        /// <param name="window">The GTK chooser.</param>
        private void ObserveEmptySelection(nint window)
        {
            var entry = FindFolderNameEntry(window);
            if (entry == 0)
            {
                throw new InvalidOperationException("The native folder-name entry is unavailable after deselection.");
            }

            EmptyObserved = Events == 0;
            EmptyNativeNames = [.. SelectedNames(window)];
            EmptyEntry = Marshal.PtrToStringUTF8((nint)Call("GetEntryText", entry)!);
            if (_clearName)
            {
                NativeMethods.EscapeGrabFocus(entry);
                ClearInput = (nint)Call("GetStartupFocus", window)! == entry && SendEntryClearKeys(window);
                return;
            }

            SubmitMultipleSelection(window, _cancel);
        }

        /// <summary>Submits only after native keyboard editing has produced an empty entry and list.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tree">The native list.</param>
        private void SubmitClearedEntry(nint window, nint tree)
        {
            var entry = FindFolderNameEntry(window);
            if (entry == 0 || tree == 0 || NativeMethods.CountSelectedTreeRows(NativeMethods.TreeSelection(tree)) != 0 ||
                Marshal.PtrToStringUTF8((nint)Call("GetEntryText", entry)!) is not { Length: 0 })
            {
                return;
            }

            ClearObserved = Events == 0 && ClearInput;
            SubmitMultipleSelection(window, _cancel);
        }

        /// <summary>Snapshots the tentative selection before an optional veto.</summary>
        /// <param name="sender">The public dialog.</param>
        /// <param name="args">The cancellation decision.</param>
        private void OnFolderOk(object? sender, CancelEventArgs args)
        {
            Events++;
            Observed = Dialog.FolderNames;
            args.Cancel = _veto;
        }
    }
}
