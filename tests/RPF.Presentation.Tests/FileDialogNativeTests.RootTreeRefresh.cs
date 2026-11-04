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
    private static (bool? Result, bool Created, bool Renamed, bool Deleted, bool Preserved) ExerciseFolderRootTreeRefresh(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "refresh-root")).FullName;
        var kept = Directory.CreateDirectory(Path.Combine(root, "m-kept")).FullName;
        var selected = Directory.CreateDirectory(Path.Combine(kept, "nested")).FullName;
        var created = Path.Combine(root, "a-created");
        var renamed = Path.Combine(root, "z-renamed");
        var hidden = Path.Combine(root, ".hidden");
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = selected, AddToRecent = false };
        var stage = RefreshInitialStage;
        var sawCreated = false;
        var sawRenamed = false;
        var sawDeleted = false;
        var preserved = true;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (tick >= RefreshTimeoutTick)
            {
                throw new InvalidOperationException($"Folder tree refresh stalled at stage {stage}, folder {CurrentFolder(window)}.");
            }

            if (message || tick < SelectionTick)
            {
                return;
            }

            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0)
            {
                return;
            }

            if (stage == RefreshInitialStage && CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, RefreshSelectedFirstChildPath) && IsExpanded(tree, "0:0"))
            {
                _ = Directory.CreateDirectory(hidden);
                _ = Directory.CreateDirectory(created);
                stage = RefreshCreatedStage;
            }
            else if (stage == RefreshCreatedStage && TreeRowFolder(tree, "0:0") == created && TreeRowFolder(tree, "0:1") == kept && TreeRowFolder(tree, "0:2") is null)
            {
                sawCreated = true;
                preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:1:0") && IsExpanded(tree, "0:1");
                Directory.Move(created, renamed);
                stage = RefreshRenamedStage;
            }
            else if (stage == RefreshRenamedStage && TreeRowFolder(tree, "0:0") == kept && TreeRowFolder(tree, "0:1") == renamed && TreeRowFolder(tree, "0:2") is null)
            {
                sawRenamed = true;
                preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, RefreshSelectedFirstChildPath) && IsExpanded(tree, "0:0");
                Directory.Delete(renamed);
                stage = RefreshDeletedStage;
            }
            else if (stage == RefreshDeletedStage && TreeRowFolder(tree, "0:0") == kept && TreeRowFolder(tree, "0:1") is null)
            {
                sawDeleted = true;
                preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, RefreshSelectedFirstChildPath) && IsExpanded(tree, "0:0");
                NativeMethods.Respond(window, Cancel);
                stage = RefreshCompletedStage;
            }
        });
        return (result, sawCreated, sawRenamed, sawDeleted, preserved);
    }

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
