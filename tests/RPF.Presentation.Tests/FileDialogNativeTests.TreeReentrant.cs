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
    /// <summary>Handles the GTK tree-selection changed signal.</summary>
    /// <param name="selection">The selection that changed.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void TreeReentrantSelectionChanged(nint selection, nint data);

    /// <summary>Checks that nested synchronization preserves the outer selection guard.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyTreeReentrantSynchronization()
    {
        var root = Directory.CreateTempSubdirectory("rpf-tree-reentrant-");
        try
        {
            var observation = ExerciseTreeReentrantSynchronization(root.FullName);
            await Assert.That(observation.Result).IsFalse();
            await Assert.That(observation.CallbackInvoked).IsTrue();
            await Assert.That(observation.GuardedBefore).IsTrue();
            await Assert.That(observation.NavigationRequests).IsEqualTo(0);
            await Assert.That(observation.GuardedAfter).IsTrue();
            await Assert.That(observation.GuardedAfterOuter).IsFalse();
            await Assert.That(observation.CallbackFailure).IsNull();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Reenters synchronization from the GTK selection-changed signal.</summary>
    /// <param name="root">The current directory and root of the tree.</param>
    /// <returns>The observations from the GTK owner thread.</returns>
    private static (bool? Result, bool CallbackInvoked, bool GuardedBefore, bool GuardedAfter, bool GuardedAfterOuter, int NavigationRequests, Exception? CallbackFailure)
        ExerciseTreeReentrantSynchronization(string root)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        var callbackInvoked = false;
        var guardedBefore = false;
        var guardedAfter = false;
        var guardedAfterOuter = false;
        var navigationRequests = 0;
        Exception? callbackFailure = null;
        var ran = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (ran || message || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            ran = true;
            var treeType = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
            using var tree = (IDisposable)Activator.CreateInstance(treeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [FileChooser(window), root, false, null], null)!;
            var selection = (nint)treeType.GetField("_selection", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tree)!;
            var guard = treeType.GetField("_synchronizing", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var restore = treeType.GetMethod("RestoreCurrentFolderSelection", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Action>(tree);
            NativeMethods.TreeReentrantUnselectAll(selection);
            treeType.GetProperty("NavigationRequested", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(tree, (Action<string>)(_ => navigationRequests++));

            TreeReentrantSelectionChanged callback = (_, _) =>
            {
                if (callbackInvoked)
                {
                    return;
                }

                callbackInvoked = true;
                try
                {
                    guardedBefore = (bool)guard.GetValue(tree)!;
                    restore();
                    guardedAfter = (bool)guard.GetValue(tree)!;

                    // A further synchronous selection change still belongs to the outer operation.
                    ChangeTreeSelection(selection);
                }
                catch (Exception exception)
                {
                    callbackFailure = exception;
                }
            };
            guardedAfterOuter = RestoreWithSelectionSignal(selection, callback, restore, guard, tree);
            NativeMethods.Respond(window, Cancel);
        });

        return (result, callbackInvoked, guardedBefore, guardedAfter, guardedAfterOuter, navigationRequests, callbackFailure);
    }

    /// <summary>Restores the folder while the test selection callback is connected.</summary>
    /// <param name="selection">The GTK tree selection.</param>
    /// <param name="callback">The callback to connect.</param>
    /// <param name="restore">The synchronization operation.</param>
    /// <param name="guard">The synchronization field.</param>
    /// <param name="tree">The tree instance.</param>
    /// <returns>The guard value after the operation returns.</returns>
    private static bool RestoreWithSelectionSignal(nint selection, TreeReentrantSelectionChanged callback, Action restore, FieldInfo guard, object tree)
    {
        var signal = NativeMethods.CloseTestConnect(selection, "changed", Marshal.GetFunctionPointerForDelegate(callback), 0, 0, 0);
        try
        {
            restore();
            return (bool)guard.GetValue(tree)!;
        }
        finally
        {
            if (signal != 0)
            {
                NativeMethods.TreeReentrantDisconnect(selection, signal);
            }

            GC.KeepAlive(callback);
        }
    }

    /// <summary>Raises a further selection change during the outer synchronization.</summary>
    /// <param name="selection">The GTK tree selection.</param>
    private static void ChangeTreeSelection(nint selection)
    {
        NativeMethods.TreeReentrantUnselectAll(selection);
        var path = NativeMethods.TreePath("0");
        try
        {
            NativeMethods.SelectTreePath(selection, path);
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }
    }

    /// <summary>Native operations used by the reentrant tree test.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Clears the current tree selection.</summary>
        /// <param name="selection">The tree selection.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_selection_unselect_all")]
        internal static partial void TreeReentrantUnselectAll(nint selection);

        /// <summary>Disconnects the test callback before its delegate is released.</summary>
        /// <param name="instance">The signal owner.</param>
        /// <param name="signal">The signal handler identifier.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_handler_disconnect")]
        internal static partial void TreeReentrantDisconnect(nint instance, nuint signal);
    }
}
