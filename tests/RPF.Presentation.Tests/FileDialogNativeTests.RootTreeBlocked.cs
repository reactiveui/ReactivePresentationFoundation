// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The number of GTK ticks observed while a reader is blocked.</summary>
    private const int BlockedResponsiveTicks = 4;

    /// <summary>The watchdog limit for the blocked reader.</summary>
    private const int BlockedTimeoutSeconds = 30;

    /// <summary>Holds a snapshot worker while checking that the chooser remains responsive.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The observations made on the GTK owner thread.</returns>
    private static (bool? Result, int ResponsiveTicks, bool WorkerThread, bool TimedOut, bool ChildVisible) ExerciseFolderRootTreeBlocked(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "blocked-root")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(root, "child")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        var reader = new BlockedTreeGateReader(root, child, Environment.CurrentManagedThreadId);
        IDisposable? tree = null;
        MethodInfo? throwIfFailed = null;
        nint treeView = 0;
        var responsiveTicks = 0;
        var childVisible = false;
        try
        {
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick)
                {
                    return;
                }

                if (tree is null)
                {
                    if (CurrentFolder(window) != root)
                    {
                        return;
                    }

                    (tree, treeView, throwIfFailed) = CreateBlockedTree(window, root, reader);
                }

                _ = throwIfFailed!.Invoke(tree, null);
                if (reader.Started && !reader.Released)
                {
                    if (CurrentFolder(window) == root)
                    {
                        responsiveTicks++;
                    }

                    if (responsiveTicks >= BlockedResponsiveTicks)
                    {
                        reader.Release();
                    }
                }
                else if (reader.Released && TreeRowFolder(treeView, "0:0") == child)
                {
                    childVisible = true;
                    tree.Dispose();
                    tree = null;
                    NativeMethods.Respond(window, Cancel);
                }
            });
            return (result, responsiveTicks, reader.WorkerThread, reader.TimedOut, childVisible);
        }
        finally
        {
            reader.Release();
            tree?.Dispose();
        }
    }

    /// <summary>Creates and expands a tree using the controlled snapshot reader.</summary>
    /// <param name="window">The native chooser.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="reader">The controlled snapshot reader.</param>
    /// <returns>The owned tree, its view, and its pump method.</returns>
    private static (IDisposable Tree, nint View, MethodInfo Pump) CreateBlockedTree(nint window, string root, BlockedTreeGateReader reader)
    {
        var framework = typeof(FileDialog).Assembly;
        var treeType = framework.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var readerType = framework.GetType("Microsoft.Win32.GtkFolderSnapshotReader", throwOnError: true)!;
        var readMethod = typeof(BlockedTreeGateReader).GetMethod(nameof(BlockedTreeGateReader.Read), BindingFlags.Instance | BindingFlags.Public)!;
        var injectedReader = Delegate.CreateDelegate(readerType, reader, readMethod);
        var tree = (IDisposable)Activator.CreateInstance(treeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [FileChooser(window), root, false, injectedReader], null)!;
        var widget = (nint)treeType.GetProperty("Widget", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tree)!;
        var treeView = FindRootTree(widget);
        if (treeView == 0)
        {
            tree.Dispose();
            throw new InvalidOperationException("The injected GTK folder tree was not created.");
        }

        var path = NativeMethods.TreePath("0");
        try
        {
            _ = NativeMethods.ExpandTreeRow(treeView, path, 0);
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }

        return (tree, treeView, treeType.GetMethod("ThrowIfFailed", BindingFlags.Instance | BindingFlags.NonPublic)!);
    }

    /// <summary>Checks that GTK ticks continued during a blocked snapshot and its result was applied.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTreeBlocked((bool? Result, int ResponsiveTicks, bool WorkerThread, bool TimedOut, bool ChildVisible) observed)
    {
        await Assert.That(observed.Result).IsFalse();
        await Assert.That(observed.ResponsiveTicks >= BlockedResponsiveTicks).IsTrue();
        await Assert.That(observed.WorkerThread).IsTrue();
        await Assert.That(observed.TimedOut).IsFalse();
        await Assert.That(observed.ChildVisible).IsTrue();
    }

    /// <summary>Provides a bounded, managed-only snapshot gate for the native responsiveness probe.</summary>
    /// <param name="root">The tree root.</param>
    /// <param name="child">The fixture child.</param>
    /// <param name="ownerThread">The GTK owner thread.</param>
    private sealed class BlockedTreeGateReader(string root, string child, int ownerThread)
    {
        /// <summary>Whether the reader ran on a worker thread.</summary>
        private int _workerThread;

        /// <summary>Whether the watchdog expired.</summary>
        private int _timedOut;

        /// <summary>Whether a worker entered the reader.</summary>
        private int _started;

        /// <summary>Whether the worker can finish.</summary>
        private int _released;

        /// <summary>Gets whether a worker entered the reader.</summary>
        public bool Started => Volatile.Read(ref _started) != 0;

        /// <summary>Gets whether the worker can finish.</summary>
        public bool Released => Volatile.Read(ref _released) != 0;

        /// <summary>Gets whether the reader ran away from the GTK owner thread.</summary>
        public bool WorkerThread => Volatile.Read(ref _workerThread) != 0;

        /// <summary>Gets whether the watchdog released the blocked operation.</summary>
        public bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <summary>Allows blocked workers to finish.</summary>
        public void Release() => Volatile.Write(ref _released, 1);

        /// <summary>Waits for the GTK probe and returns the fixture's children.</summary>
        /// <param name="folder">The folder to enumerate.</param>
        /// <param name="showHidden">Whether hidden folders are requested.</param>
        /// <param name="paths">The child folders.</param>
        /// <param name="hasLinks">Whether links were observed.</param>
        /// <returns>Whether the snapshot succeeded.</returns>
        public bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = showHidden;
            if (Environment.CurrentManagedThreadId != ownerThread)
            {
                Volatile.Write(ref _workerThread, 1);
            }

            Volatile.Write(ref _started, 1);
            if (!SpinWait.SpinUntil(() => Released, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
            {
                Volatile.Write(ref _timedOut, 1);
                paths = [];
                hasLinks = false;
                return false;
            }

            paths = string.Equals(folder, root, StringComparison.Ordinal) ? [child] : [];
            hasLinks = false;
            return true;
        }
    }
}
