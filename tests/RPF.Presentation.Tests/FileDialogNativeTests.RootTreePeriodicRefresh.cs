// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Allows time for the periodic sweep and a loaded GTK chooser.</summary>
    private const int PeriodicRefreshTimeoutTicks = 400;

    /// <summary>Verifies a loaded tree is refreshed when a watch reports no changes.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool InitiallyLoaded, bool Refreshed, int ReadsAfterChange) ExerciseRootTreePeriodicRefresh(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "periodic-refresh-root")).FullName;
        var first = Directory.CreateDirectory(Path.Combine(root, "first")).FullName;
        var second = Directory.CreateDirectory(Path.Combine(root, "second")).FullName;
        var snapshot = new PeriodicSnapshot(root, first, second);
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        IDisposable? tree = null;
        MethodInfo? pump = null;
        nint view = 0;
        var loaded = false;
        var refreshed = false;
        var settled = new Stopwatch();
        try
        {
            var result = Drive(
                () => dialog.ShowDialog(),
                (window, message, tick) =>
                {
                    if (message || tick < SelectionTick || CurrentFolder(window) != root)
                    {
                        return;
                    }

                    if (tree is null)
                    {
                        (tree, view, pump) = CreatePeriodicRefreshTree(window, root, snapshot);
                    }

                    _ = pump!.Invoke(tree, null);
                    if (!loaded && TreeRowFolder(view, "0:0") == first && TreeRowFolder(view, "0:1") is null)
                    {
                        loaded = true;
                        settled.Start();
                    }
                    else if (loaded && !snapshot.Changed && settled.Elapsed >= TimeSpan.FromSeconds(1))
                    {
                        // Only the injected snapshot changes: both directories existed before the watcher started.
                        snapshot.Change();
                    }
                    else if (snapshot.Changed && TreeRowFolder(view, "0:0") == second && TreeRowFolder(view, "0:1") is null)
                    {
                        refreshed = true;
                        tree.Dispose();
                        tree = null;
                        NativeMethods.Respond(window, Cancel);
                    }
                },
                PeriodicRefreshTimeoutTicks);
            return (result, loaded, refreshed, snapshot.ReadsAfterChange);
        }
        finally
        {
            tree?.Dispose();
        }
    }

    /// <summary>Creates an expanded tree using a controlled snapshot and a real, quiet watcher.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="snapshot">The controlled snapshot.</param>
    /// <returns>The tree, view, and owner-thread pump.</returns>
    private static (IDisposable Tree, nint View, MethodInfo Pump) CreatePeriodicRefreshTree(nint window, string root, PeriodicSnapshot snapshot)
    {
        var framework = typeof(FileDialog).Assembly;
        var treeType = framework.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var readerType = framework.GetType("Microsoft.Win32.GtkFolderSnapshotReader", throwOnError: true)!;
        var read = typeof(PeriodicSnapshot).GetMethod(nameof(PeriodicSnapshot.Read), BindingFlags.Instance | BindingFlags.Public)!;
        var reader = Delegate.CreateDelegate(readerType, snapshot, read);
        Func<string, FileSystemWatcher> factory = static path => new(path);
        var tree = (IDisposable)Activator.CreateInstance(treeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [FileChooser(window), root, false, reader, null, factory], null)!;
        try
        {
            var widget = (nint)treeType.GetProperty("Widget", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tree)!;
            var view = FindRootTree(widget);
            if (view == 0)
            {
                throw new InvalidOperationException("The injected GTK folder tree was not created.");
            }

            var path = NativeMethods.TreePath("0");
            try
            {
                _ = NativeMethods.ExpandTreeRow(view, path, 0);
            }
            finally
            {
                NativeMethods.FreeTreePath(path);
            }

            return (tree, view, treeType.GetMethod("ThrowIfFailed", BindingFlags.Instance | BindingFlags.NonPublic)!);
        }
        catch
        {
            tree.Dispose();
            throw;
        }
    }

    /// <summary>Asserts the snapshot-only change reached the loaded tree.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreePeriodicRefresh((bool? Result, bool InitiallyLoaded, bool Refreshed, int ReadsAfterChange) observed)
    {
        await Assert.That(observed.InitiallyLoaded).IsTrue();
        await Assert.That(observed.ReadsAfterChange > 0).IsTrue();
        await Assert.That(observed.Refreshed).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Returns one of two snapshots without changing the watched directory.</summary>
    /// <param name="root">The watched folder.</param>
    /// <param name="first">The initial child.</param>
    /// <param name="second">The replacement child.</param>
    private sealed class PeriodicSnapshot(string root, string first, string second)
    {
        /// <summary>Whether the replacement snapshot has been selected.</summary>
        private int _changed;

        /// <summary>Root reads that observed the replacement snapshot.</summary>
        private int _readsAfterChange;

        /// <summary>Gets whether the snapshot was changed.</summary>
        internal bool Changed => Volatile.Read(ref _changed) != 0;

        /// <summary>Gets the number of root reads after the change.</summary>
        internal int ReadsAfterChange => Volatile.Read(ref _readsAfterChange);

        /// <summary>Reads a snapshot containing no visible links.</summary>
        /// <param name="folder">The folder to read.</param>
        /// <param name="showHidden">Whether hidden entries are requested.</param>
        /// <param name="paths">The resulting paths.</param>
        /// <param name="hasLinks">Whether links were found.</param>
        /// <returns>Whether reading succeeded.</returns>
        public bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = showHidden;
            var changed = Changed;
            if (changed && string.Equals(folder, root, StringComparison.Ordinal))
            {
                _ = Interlocked.Increment(ref _readsAfterChange);
            }

            paths = string.Equals(folder, root, StringComparison.Ordinal) ? [changed ? second : first] : [];
            hasLinks = false;
            return true;
        }

        /// <summary>Switches to the replacement snapshot.</summary>
        internal void Change() => Volatile.Write(ref _changed, 1);
    }
}
