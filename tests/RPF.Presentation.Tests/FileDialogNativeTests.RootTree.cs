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
    /// <summary>Exercises just the rooted tree on the existing GTK owner thread.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTreeScenario()
    {
        var root = Directory.CreateTempSubdirectory("rpf-native-root-tree-");
        try
        {
            var periodicRefresh = ExerciseRootTreePeriodicRefresh(root.FullName);
            var stubUnsupported = ConfigureIdentityStub(root.FullName);
            var tree = ExerciseFolderRootTree(root.FullName);
            var sync = ExerciseFolderRootTreeSync(root.FullName);
            var refresh = ExerciseFolderRootTreeRefresh(root.FullName);
            var cyclicLink = ExerciseFolderRootTreeCyclicLink(root.FullName);
            var replacement = ExerciseFolderRootTreeReplacement(root.FullName);
            var recreation = ExerciseRootRecreation(root.FullName);
            var parentReplacement = ExerciseRootAncestorReplacement(root.FullName, targetLink: false);
            var targetReplacement = ExerciseRootAncestorReplacement(root.FullName, targetLink: true);
            var dangling = ExerciseFolderRootTreeDanglingLink(root.FullName);
            var unexpanded = ExerciseFolderRootTreeUnexpandedLink(root.FullName);
            var bulk = ExerciseFolderRootTreeBulk(root.FullName);
            var blocked = ExerciseFolderRootTreeBlocked(root.FullName);
            var close = RunOnGtkWorker(ObserveChooserClose);
            var messageClosed = RunOnGtkWorker(ObserveMessageClose);
            var afterAcceptance = RunOnGtkWorker(() => ObserveCloseAfterAcceptance(root.FullName));
            var linkOptions = (ObserveDereferenceMutation(root.FullName, true), ObserveDereferenceMutation(root.FullName, false));
            var responses = RunOnGtkWorker(static () => (ObserveTwoResponses(Yes, No), ObserveTwoResponses(No, Yes), ObserveTwoResponses(0, Yes)));
            var queuedResponse = RunOnGtkWorker(ObserveQueuedResponse);
            var hidden = Environment.GetEnvironmentVariable("GSETTINGS_BACKEND") == "memory"
                ? new[] { ObserveHiddenVisibility(root.FullName, false, false), ObserveHiddenVisibility(root.FullName, true, false), ObserveHiddenVisibility(root.FullName, false, true) }
                : [];
            await VerifyFolderRootTree(tree);
            await VerifyFolderRootTreeSync(sync);
            await VerifyFolderRootTreeRefresh(refresh);
            await VerifyRootTreePeriodicRefresh(periodicRefresh);
            await VerifyFolderRootTreeCyclicLink(cyclicLink);
            await VerifyFolderRootTreeReplacement(replacement);
            await VerifyRootRecreation(recreation);
            await VerifyRootAncestorReplacement(parentReplacement);
            await VerifyRootAncestorReplacement(targetReplacement);
            await VerifyFolderRootTreeDanglingLink(dangling);
            await VerifyFolderRootTreeUnexpandedLink(unexpanded);
            await VerifyFolderRootTreeBulk(bulk);
            await VerifyFolderRootTreeBlocked(blocked);
            await VerifyNativeClose(close, messageClosed, afterAcceptance);
            await VerifyDereferenceMutations(linkOptions);
            await VerifyResponseOrdering(responses, queuedResponse);
            await VerifyHiddenObservations(hidden);
            await Assert.That(stubUnsupported).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Uses the root tree to navigate two levels and accept the resulting folder.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The observed result and navigation states.</returns>
    private static (bool? Result, bool Initial, bool Child, bool Grandchild, string Actual, string Expected) ExerciseFolderRootTree(string parent)
    {
        const int childSelected = 1;
        const int grandchildSelected = 2;
        const int readyToAccept = 3;
        const int diagnosticTick = 150;
        var root = Directory.CreateDirectory(Path.Combine(parent, "tree-root")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(root, "child")).FullName;
        var grandchild = Directory.CreateDirectory(Path.Combine(child, "grandchild")).FullName;
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = parent, AddToRecent = false };
        var initial = false;
        var visitedChild = false;
        var visitedGrandchild = false;
        var stage = 0;
        var result = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
        {
            var current = CurrentFolder(window);
            if (tick == diagnosticTick)
            {
                throw new InvalidOperationException($"Folder tree stalled at stage {stage}, folder {current}, initial {initial}.");
            }

            if (stage == 0 && tick >= SelectionTick && current == parent)
            {
                var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                if (tree == 0)
                {
                    return;
                }

                initial = true;
                ExpandAndSelect(tree, "0", "0:0");
                if (TreeRowFolder(tree, "0:0") == child)
                {
                    stage = childSelected;
                }
            }
            else if (stage == childSelected && current == child)
            {
                visitedChild = true;
                var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                ExpandAndSelect(tree, "0:0", "0:0:0");
                if (TreeRowFolder(tree, "0:0:0") == grandchild)
                {
                    stage = grandchildSelected;
                }
            }
            else if (stage == grandchildSelected && current == grandchild)
            {
                visitedGrandchild = true;
                stage = readyToAccept;
            }
            else if (stage == readyToAccept)
            {
                SelectFolderWhenLoaded(window, tick, grandchild);
            }
        });
        return (result, initial, visitedChild, visitedGrandchild, dialog.FolderName, grandchild);
    }

    /// <summary>Checks the tree's initial state and selected nested path.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTree((bool? Result, bool Initial, bool Child, bool Grandchild, string Actual, string Expected) observed)
    {
        await Assert.That(observed.Initial).IsTrue();
        await Assert.That(observed.Child).IsTrue();
        await Assert.That(observed.Grandchild).IsTrue();
        await Assert.That(observed.Result).IsTrue();
        await Assert.That(observed.Actual).IsEqualTo(observed.Expected);
    }

    /// <summary>Finds the tree by its widget name in the chooser's extra widget.</summary>
    /// <param name="widget">The current widget.</param>
    /// <returns>The tree, or zero if absent.</returns>
    private static nint FindRootTree(nint widget)
    {
        if (widget == 0)
        {
            return 0;
        }

        if (Marshal.PtrToStringUTF8(NativeMethods.WidgetName(widget)) == "rpf-folder-root-tree")
        {
            return widget;
        }

        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0)
        {
            return 0;
        }

        var children = NativeMethods.ContainerChildren(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var result = FindRootTree(Marshal.ReadIntPtr(node));
                if (result != 0)
                {
                    return result;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeWindows(children);
        }
    }

    /// <summary>Expands one tree row and selects its child.</summary>
    /// <param name="tree">The GTK tree view.</param>
    /// <param name="parent">The parent tree path.</param>
    /// <param name="child">The child tree path.</param>
    private static void ExpandAndSelect(nint tree, string parent, string child)
    {
        var parentPath = NativeMethods.TreePath(parent);
        var childPath = NativeMethods.TreePath(child);
        try
        {
            _ = NativeMethods.ExpandTreeRow(tree, parentPath, 0);
            NativeMethods.SelectTreePath(NativeMethods.TreeSelection(tree), childPath);
        }
        finally
        {
            NativeMethods.FreeTreePath(childPath);
            NativeMethods.FreeTreePath(parentPath);
        }
    }

    /// <summary>Native tree operations used by the UI probe.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a tree path from its GTK representation.</summary>
        /// <param name="value">The tree path text.</param>
        /// <returns>The owned path.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_path_new_from_string", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint TreePath(string value);

        /// <summary>Frees a tree path.</summary>
        /// <param name="path">The owned path.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_path_free")]
        internal static partial void FreeTreePath(nint path);

        /// <summary>Expands a tree row.</summary>
        /// <param name="tree">The tree view.</param>
        /// <param name="path">The row path.</param>
        /// <param name="all">Whether to expand all descendants.</param>
        /// <returns>Nonzero if the row expanded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_view_expand_row")]
        internal static partial int ExpandTreeRow(nint tree, nint path, int all);

        /// <summary>Gets the tree selection object.</summary>
        /// <param name="tree">The tree view.</param>
        /// <returns>The borrowed selection.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_view_get_selection")]
        internal static partial nint TreeSelection(nint tree);

        /// <summary>Selects a tree path.</summary>
        /// <param name="selection">The tree selection.</param>
        /// <param name="path">The row path.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_selection_select_path")]
        internal static partial void SelectTreePath(nint selection, nint path);
    }
}
