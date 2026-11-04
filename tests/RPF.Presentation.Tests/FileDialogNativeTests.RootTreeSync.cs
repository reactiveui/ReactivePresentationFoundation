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
    /// <summary>Navigates the chooser externally and then navigates through its root tree.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The native synchronization observations.</returns>
    private static (bool? Result, bool InitialDeep, bool Root, bool Deep, bool Outside, bool Hidden, bool TreeNavigation) ExerciseFolderRootTreeSync(string parent)
    {
        var probe = new FolderTreeSyncProbe(parent);
        var result = Drive(() => probe.Dialog.ShowDialog(), probe.Step);
        return (result, probe.InitialDeep, probe.RootSelected, probe.DeepSelected, probe.OutsideCleared, probe.HiddenCleared, probe.TreeNavigation);
    }

    /// <summary>Checks observations after navigation from both chooser and tree.</summary>
    /// <param name="observed">The native synchronization observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTreeSync((bool? Result, bool InitialDeep, bool Root, bool Deep, bool Outside, bool Hidden, bool TreeNavigation) observed)
    {
        await Assert.That(observed.InitialDeep).IsTrue();
        await Assert.That(observed.Root).IsTrue();
        await Assert.That(observed.Deep).IsTrue();
        await Assert.That(observed.Outside).IsTrue();
        await Assert.That(observed.Hidden).IsTrue();
        await Assert.That(observed.TreeNavigation).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Waits for a folder to remain current over several GTK timer ticks.</summary>
    /// <param name="current">The current chooser folder.</param>
    /// <param name="expected">The requested chooser folder.</param>
    /// <param name="settled">The consecutive matching ticks.</param>
    /// <param name="required">The required number of matching ticks.</param>
    /// <returns>Whether the chooser has settled at the requested folder.</returns>
    private static bool SettleAt(string? current, string expected, ref int settled, int required)
    {
        settled = current == expected ? settled + 1 : 0;
        if (settled < required)
        {
            return false;
        }

        settled = 0;
        return true;
    }

    /// <summary>Checks that exactly one specified tree row is selected.</summary>
    /// <param name="tree">The root tree view.</param>
    /// <param name="value">The GTK path to check.</param>
    /// <returns>Whether the path is the only selected row.</returns>
    private static bool IsOnlyTreePathSelected(nint tree, string value)
    {
        var path = NativeMethods.TreePath(value);
        try
        {
            var selection = NativeMethods.TreeSelection(tree);
            return NativeMethods.CountSelectedTreeRows(selection) == 1 && NativeMethods.IsTreePathSelected(selection, path) != 0;
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }
    }

    /// <summary>Native selection observations used by the UI probe.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Counts selected rows.</summary>
        /// <param name="selection">The tree selection.</param>
        /// <returns>The selected row count.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_selection_count_selected_rows")]
        internal static partial int CountSelectedTreeRows(nint selection);

        /// <summary>Checks whether a path is selected.</summary>
        /// <param name="selection">The tree selection.</param>
        /// <param name="path">The GTK tree path.</param>
        /// <returns>Nonzero if selected.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_selection_path_is_selected")]
        internal static partial int IsTreePathSelected(nint selection, nint path);
    }

    /// <summary>Drives chooser and tree navigation through a sequence of stable states.</summary>
    private sealed class FolderTreeSyncProbe
    {
        /// <summary>The initial parent navigation stage.</summary>
        private const int ParentRequested = -1;

        /// <summary>The root navigation stage.</summary>
        private const int RootRequested = 1;

        /// <summary>The deep navigation stage.</summary>
        private const int DeepRequested = 2;

        /// <summary>The outside navigation stage.</summary>
        private const int OutsideRequested = 3;

        /// <summary>The hidden folder navigation stage.</summary>
        private const int HiddenRequested = 4;

        /// <summary>The tree-driven navigation stage.</summary>
        private const int TreeRequested = 5;

        /// <summary>The number of ticks to establish stable navigation.</summary>
        private const int SettleTicks = 3;

        /// <summary>The tick at which to report a stalled scenario.</summary>
        private const int DiagnosticTick = 150;

        /// <summary>The initial folder outside the tree.</summary>
        private readonly string _parent;

        /// <summary>The tree root.</summary>
        private readonly string _root;

        /// <summary>The first child folder.</summary>
        private readonly string _child;

        /// <summary>The nested child folder.</summary>
        private readonly string _deep;

        /// <summary>A hidden child folder.</summary>
        private readonly string _hidden;

        /// <summary>A folder outside the tree.</summary>
        private readonly string _outside;

        /// <summary>The current probe stage.</summary>
        private int _stage;

        /// <summary>The number of stable current-folder observations.</summary>
        private int _settled;

        /// <summary>Initializes a new instance of the <see cref="FolderTreeSyncProbe"/> class.</summary>
        /// <param name="parent">The test parent folder.</param>
        internal FolderTreeSyncProbe(string parent)
        {
            _parent = parent;
            _root = Directory.CreateDirectory(Path.Combine(parent, "sync-root")).FullName;
            _child = Directory.CreateDirectory(Path.Combine(_root, "child")).FullName;
            _deep = Directory.CreateDirectory(Path.Combine(_child, "deep")).FullName;
            _hidden = Directory.CreateDirectory(Path.Combine(_root, ".hidden")).FullName;
            _outside = Directory.CreateDirectory(Path.Combine(parent, "outside")).FullName;
            Dialog = new() { RootDirectory = _root, InitialDirectory = _deep, ShowHiddenItems = false, AddToRecent = false };
        }

        /// <summary>Gets the dialog under test.</summary>
        internal OpenFolderDialog Dialog { get; }

        /// <summary>Gets whether the initial deep folder was selected.</summary>
        internal bool InitialDeep { get; private set; }

        /// <summary>Gets whether navigation selected the root.</summary>
        internal bool RootSelected { get; private set; }

        /// <summary>Gets whether navigation selected a deep folder.</summary>
        internal bool DeepSelected { get; private set; }

        /// <summary>Gets whether navigation outside the root cleared selection.</summary>
        internal bool OutsideCleared { get; private set; }

        /// <summary>Gets whether a hidden folder cleared selection.</summary>
        internal bool HiddenCleared { get; private set; }

        /// <summary>Gets whether tree navigation remained stable.</summary>
        internal bool TreeNavigation { get; private set; }

        /// <summary>Advances the native chooser probe.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="message">Whether the window is a message dialog.</param>
        /// <param name="tick">The timer tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message)
            {
                throw new InvalidOperationException("Unexpected GTK message dialog during folder synchronization.");
            }

            var current = CurrentFolder(window);
            if (tick == DiagnosticTick)
            {
                throw new InvalidOperationException($"Folder tree synchronization stalled at stage {_stage}, folder {current}.");
            }

            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0 || tick < SelectionTick)
            {
                return;
            }

            Advance(window, tree, current);
        }

        /// <summary>Handles each navigation stage after the GTK chooser is ready.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tree">The tree widget.</param>
        /// <param name="current">The current folder.</param>
        private void Advance(nint window, nint tree, string? current)
        {
            if (_stage > DeepRequested)
            {
                AdvanceAfterDeep(window, tree, current);
                return;
            }

            if (_stage == 0 && SettleAt(current, _deep, ref _settled, SettleTicks))
            {
                InitialDeep = IsOnlyTreePathSelected(tree, "0:0:0");
                _ = NativeMethods.SetCurrentFolder(window, _parent);
                _stage = ParentRequested;
            }
            else if (_stage == ParentRequested && SettleAt(current, _parent, ref _settled, SettleTicks))
            {
                _ = NativeMethods.SetCurrentFolder(window, _root);
                _stage = RootRequested;
            }
            else if (_stage == RootRequested && SettleAt(current, _root, ref _settled, SettleTicks))
            {
                RootSelected = IsOnlyTreePathSelected(tree, "0");
                _ = NativeMethods.SetCurrentFolder(window, _deep);
                _stage = DeepRequested;
            }
            else if (_stage == DeepRequested && SettleAt(current, _deep, ref _settled, SettleTicks))
            {
                DeepSelected = IsOnlyTreePathSelected(tree, "0:0:0");
                _ = NativeMethods.SetCurrentFolder(window, _outside);
                _stage = OutsideRequested;
            }
        }

        /// <summary>Handles navigation outside the tree and back into it.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tree">The tree widget.</param>
        /// <param name="current">The current folder.</param>
        private void AdvanceAfterDeep(nint window, nint tree, string? current)
        {
            if (_stage == OutsideRequested && SettleAt(current, _outside, ref _settled, SettleTicks))
            {
                OutsideCleared = NativeMethods.CountSelectedTreeRows(NativeMethods.TreeSelection(tree)) == 0;
                _ = NativeMethods.SetCurrentFolder(window, _hidden);
                _stage = HiddenRequested;
            }
            else if (_stage == HiddenRequested && SettleAt(current, _hidden, ref _settled, SettleTicks))
            {
                HiddenCleared = NativeMethods.CountSelectedTreeRows(NativeMethods.TreeSelection(tree)) == 0;
                ExpandAndSelect(tree, "0", "0:0");
                _stage = TreeRequested;
            }
            else if (_stage == TreeRequested && SettleAt(current, _child, ref _settled, SettleTicks))
            {
                TreeNavigation = IsOnlyTreePathSelected(tree, "0:0");
                NativeMethods.Respond(window, Cancel);
            }
        }
    }
}
