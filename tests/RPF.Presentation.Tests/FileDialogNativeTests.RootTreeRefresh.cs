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
    /// <summary>The last permitted tick for the refresh scenario.</summary>
    private const int RefreshTimeoutTick = 150;

    /// <summary>The refresh scenario's initial state.</summary>
    private const int RefreshInitialStage = 0;

    /// <summary>The refresh scenario is waiting for a created folder.</summary>
    private const int RefreshCreatedStage = 1;

    /// <summary>The refresh scenario is waiting for a renamed folder.</summary>
    private const int RefreshRenamedStage = 2;

    /// <summary>The refresh scenario is waiting for a deleted folder.</summary>
    private const int RefreshDeletedStage = 3;

    /// <summary>The refresh scenario has finished.</summary>
    private const int RefreshCompletedStage = 4;

    /// <summary>The selected nested folder when its parent is the first child.</summary>
    private const string RefreshSelectedFirstChildPath = "0:0:0";

    /// <summary>The offset of the second row following a visible hidden folder.</summary>
    private const int RefreshSecondRowOffset = 2;

    /// <summary>Checks tree refresh with hidden folders both excluded and included.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedRootRefresh()
    {
        var root = Directory.CreateTempSubdirectory("rpf-native-root-refresh-");
        try
        {
            ResetFocusedHiddenPreference();
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "off")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "on")).FullName;
            var hiddenOff = ExerciseFolderRootTreeRefresh(first, false, out var offVisible);
            var hiddenOn = ExerciseFolderRootTreeRefresh(second, true, out var onVisible);
            await Assert.That(offVisible).IsFalse();
            await Assert.That(onVisible).IsTrue();
            await VerifyFolderRootTreeRefresh(hiddenOff);
            await VerifyFolderRootTreeRefresh(hiddenOn);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Runs all folder-root scenarios on the GTK owner thread.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The combined native observations.</returns>
    private static (
        (bool? Result, bool StartedAtRoot, bool ParentRequestAccepted, bool VisitedParent, string Name, string? Observed, string InitialHint) Root,
        (bool? Result, bool Initial, bool Child, bool Grandchild, string Actual, string Expected) Tree,
        (bool? Result, bool InitialDeep, bool Root, bool Deep, bool Outside, bool Hidden, bool TreeNavigation) Sync,
        (bool? Result, bool Created, bool Renamed, bool Deleted, bool Preserved) Refresh) ExerciseFolderRootScenarios(string parent) =>
        (ExerciseNavigationRoot(parent), ExerciseFolderRootTree(parent), ExerciseFolderRootTreeSync(parent), ExerciseFolderRootTreeRefresh(parent));

    /// <summary>Exercises live root-tree changes while a sibling subtree is selected.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The observations from the GTK thread.</returns>
    private static (bool? Result, bool Created, bool Renamed, bool Deleted, bool Preserved) ExerciseFolderRootTreeRefresh(string parent) =>
        ExerciseFolderRootTreeRefresh(parent, false, out _);

    /// <summary>Exercises refresh with a chosen hidden-folder option.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <param name="showHidden">Whether to force hidden folders visible.</param>
    /// <param name="hiddenVisible">The chooser's effective hidden-folder visibility.</param>
    /// <returns>The observations from the GTK thread.</returns>
    private static (bool? Result, bool Created, bool Renamed, bool Deleted, bool Preserved) ExerciseFolderRootTreeRefresh(
        string parent,
        bool showHidden,
        out bool hiddenVisible)
    {
        var (root, kept, selected, created, renamed, hidden) = CreateRefreshPaths(parent);
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = selected, ShowHiddenItems = showHidden, AddToRecent = false };
        var stage = RefreshInitialStage;
        var sawCreated = false;
        var sawRenamed = false;
        var sawDeleted = false;
        var preserved = true;
        var effectiveHidden = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (tick >= RefreshTimeoutTick)
            {
                throw new InvalidOperationException($"Folder tree refresh stalled at stage {stage}, folder {CurrentFolder(window)}.");
            }

            var tree = FindRefreshTree(window, message, tick);
            if (tree == 0)
            {
                return;
            }

            if (stage == RefreshInitialStage && CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, RefreshSelectedFirstChildPath) && IsExpanded(tree, "0:0"))
            {
                effectiveHidden = NativeMethods.HiddenChooserGet(window) != 0;
                _ = Directory.CreateDirectory(hidden);
                _ = Directory.CreateDirectory(created);
                stage = RefreshCreatedStage;
            }
            else if (stage == RefreshCreatedStage && RefreshRowsMatch(tree, hidden, effectiveHidden, created, kept))
            {
                sawCreated = true;
                preserved &= RefreshSelectionPreserved(tree, window, selected, effectiveHidden ? RefreshSecondRowOffset : 1);
                Directory.Move(created, renamed);
                stage = RefreshRenamedStage;
            }
            else if (stage == RefreshRenamedStage && RefreshRowsMatch(tree, hidden, effectiveHidden, kept, renamed))
            {
                sawRenamed = true;
                preserved &= RefreshSelectionPreserved(tree, window, selected, effectiveHidden ? 1 : 0);
                Directory.Delete(renamed);
                stage = RefreshDeletedStage;
            }
            else if (stage == RefreshDeletedStage && RefreshRowsMatch(tree, hidden, effectiveHidden, kept, null))
            {
                sawDeleted = true;
                preserved &= RefreshSelectionPreserved(tree, window, selected, effectiveHidden ? 1 : 0);
                NativeMethods.Respond(window, Cancel);
                stage = RefreshCompletedStage;
            }
        });
        hiddenVisible = effectiveHidden;
        return (result, sawCreated, sawRenamed, sawDeleted, preserved);
    }

    /// <summary>Creates the initial refresh scenario and its later child paths.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The root, retained child, selected child, and paths for changes.</returns>
    private static (string Root, string Kept, string Selected, string Created, string Renamed, string Hidden) CreateRefreshPaths(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "refresh-root")).FullName;
        var kept = Directory.CreateDirectory(Path.Combine(root, "m-kept")).FullName;
        var selected = Directory.CreateDirectory(Path.Combine(kept, "nested")).FullName;
        return (root, kept, selected, Path.Combine(root, "a-created"), Path.Combine(root, "z-renamed"), Path.Combine(root, ".hidden"));
    }

    /// <summary>Checks the complete visible row order after a refresh.</summary>
    /// <param name="tree">The tree widget.</param>
    /// <param name="hidden">The hidden child.</param>
    /// <param name="showHidden">Whether hidden children are visible.</param>
    /// <param name="first">The first non-hidden child.</param>
    /// <param name="second">The optional second non-hidden child.</param>
    /// <returns>Whether the loaded rows match exactly.</returns>
    private static bool RefreshRowsMatch(nint tree, string hidden, bool showHidden, string first, string? second)
    {
        if (showHidden && TreeRowFolder(tree, "0:0") != hidden)
        {
            return false;
        }

        var index = showHidden ? 1 : 0;
        return TreeRowFolder(tree, $"0:{index}") == first &&
            TreeRowFolder(tree, $"0:{index + 1}") == second &&
            (second is null || TreeRowFolder(tree, $"0:{index + RefreshSecondRowOffset}") is null);
    }

    /// <summary>Finds the root tree once the chooser is ready.</summary>
    /// <param name="window">The current native window.</param>
    /// <param name="message">Whether the window is a message dialog.</param>
    /// <param name="tick">The current timer tick.</param>
    /// <returns>The tree widget, or zero while unavailable.</returns>
    private static nint FindRefreshTree(nint window, bool message, int tick) =>
        message || tick < SelectionTick ? 0 : FindRootTree(NativeMethods.ExtraWidget(window));

    /// <summary>Checks that a selected subtree remains selected and expanded.</summary>
    /// <param name="tree">The tree widget.</param>
    /// <param name="window">The chooser.</param>
    /// <param name="selected">The selected directory.</param>
    /// <param name="index">The parent's current row index.</param>
    /// <returns>Whether the subtree state remains intact.</returns>
    private static bool RefreshSelectionPreserved(nint tree, nint window, string selected, int index) =>
        CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, $"0:{index}:0") && IsExpanded(tree, $"0:{index}");

    /// <summary>Verifies the live refresh observations.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTreeRefresh((bool? Result, bool Created, bool Renamed, bool Deleted, bool Preserved) observed)
    {
        await Assert.That(observed.Created).IsTrue();
        await Assert.That(observed.Renamed).IsTrue();
        await Assert.That(observed.Deleted).IsTrue();
        await Assert.That(observed.Preserved).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Reads a folder value, or null when the GTK row does not exist.</summary>
    /// <param name="tree">The tree view.</param>
    /// <param name="path">The GTK row path.</param>
    /// <returns>The folder at the row.</returns>
    private static unsafe string? TreeRowFolder(nint tree, string path)
    {
        const int valueStorageLength = 4;
        var model = NativeMethods.RefreshTreeModel(tree);
        long* iter = stackalloc long[8];
        long* value = stackalloc long[valueStorageLength];
        new Span<long>(value, valueStorageLength).Clear();
        if (NativeMethods.RefreshTreeGetIter(model, (nint)iter, path) == 0)
        {
            return null;
        }

        NativeMethods.RefreshTreeGetValue(model, (nint)iter, 1, (nint)value);
        try
        {
            return Marshal.PtrToStringUTF8(NativeMethods.RefreshValueGetString((nint)value));
        }
        finally
        {
            NativeMethods.RefreshValueUnset((nint)value);
        }
    }

    /// <summary>Checks whether a row remains expanded.</summary>
    /// <param name="tree">The tree view.</param>
    /// <param name="value">The GTK row path.</param>
    /// <returns>Whether GTK reports the row expanded.</returns>
    private static bool IsExpanded(nint tree, string value)
    {
        var path = NativeMethods.TreePath(value);
        try
        {
            return NativeMethods.RefreshRowExpanded(tree, path) != 0;
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }
    }

    /// <summary>Native model observations used by the refresh probe.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the borrowed tree model.</summary>
        /// <param name="tree">The tree view.</param>
        /// <returns>The model.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_view_get_model")]
        internal static partial nint RefreshTreeModel(nint tree);

        /// <summary>Looks up a GTK iterator by row path.</summary>
        /// <param name="model">The model.</param>
        /// <param name="iter">Storage for the iterator.</param>
        /// <param name="path">The GTK row path.</param>
        /// <returns>Nonzero if the row exists.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_model_get_iter_from_string", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int RefreshTreeGetIter(nint model, nint iter, string path);

        /// <summary>Reads a model value into a zeroed GValue.</summary>
        /// <param name="model">The model.</param>
        /// <param name="iter">The iterator.</param>
        /// <param name="column">The column number.</param>
        /// <param name="value">Storage for the GValue.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_model_get_value")]
        internal static partial void RefreshTreeGetValue(nint model, nint iter, int column, nint value);

        /// <summary>Gets a GValue's string.</summary>
        /// <param name="value">The GValue.</param>
        /// <returns>The borrowed string.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_value_get_string")]
        internal static partial nint RefreshValueGetString(nint value);

        /// <summary>Releases a GValue.</summary>
        /// <param name="value">The GValue.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_value_unset")]
        internal static partial void RefreshValueUnset(nint value);

        /// <summary>Checks the expansion state of a row.</summary>
        /// <param name="tree">The tree view.</param>
        /// <param name="path">The GTK row path.</param>
        /// <returns>Nonzero if expanded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_view_row_expanded")]
        internal static partial int RefreshRowExpanded(nint tree, nint path);
    }
}
