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
    /// <summary>Checks that blocked watch setup leaves GTK responsive and precedes the first scan.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedRootWatch()
    {
        var root = Directory.CreateTempSubdirectory("rpf-root-watch-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, "child")).FullName;
            var observed = ExerciseRootWatch(root.FullName, child);
            var periodicRefresh = ExerciseRootTreePeriodicRefresh(root.FullName);
            var priority = ExerciseRootTreePriority(root.FullName);
            var watchPriority = ExerciseRootTreeWatchPriority(root.FullName);
            var unsupportedPriority = ExerciseRootTreeUnsupportedPriority(root.FullName);
            var foregroundRetirement = ExerciseRootTreeForegroundRetirement(root.FullName);
            var retryRace = ExerciseRootTreeRetryRace(root.FullName);
            await Assert.That(observed.Result).IsFalse();
            await Assert.That(observed.ResponsiveTicks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(observed.WorkerThread).IsTrue();
            await Assert.That(observed.TimedOut).IsFalse();
            await Assert.That(observed.ScannedBeforeRelease).IsFalse();
            await Assert.That(observed.ChildVisible).IsTrue();
            await VerifyRootTreePeriodicRefresh(periodicRefresh);
            await VerifyRootTreePriority(priority);
            await VerifyRootTreeWatchPriority(watchPriority);
            await VerifyRootTreeUnsupportedPriority(unsupportedPriority);
            await VerifyRootTreeForegroundRetirement(foregroundRetirement);
            await VerifyRootTreeRetryRace(retryRace);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Holds a watch factory while the native chooser continues pumping.</summary>
    /// <param name="root">The root directory.</param>
    /// <param name="child">A child returned by the reader.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, int ResponsiveTicks, bool WorkerThread, bool TimedOut, bool ScannedBeforeRelease, bool ChildVisible) ExerciseRootWatch(string root, string child)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        using var gate = new WatchSetupGate(root, child, Environment.CurrentManagedThreadId);
        IDisposable? tree = null;
        MethodInfo? pump = null;
        nint view = 0;
        var ticks = 0;
        var childVisible = false;
        try
        {
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick || CurrentFolder(window) != root)
                {
                    return;
                }

                if (tree is null)
                {
                    (tree, view, pump) = CreateWatchTree(window, root, gate);
                }

                _ = pump!.Invoke(tree, null);
                if (gate.Started && !gate.Released)
                {
                    ticks++;
                    if (ticks >= BlockedResponsiveTicks)
                    {
                        gate.Release();
                    }
                }
                else if (gate.Released && TreeRowFolder(view, "0:0") == child)
                {
                    childVisible = true;
                    tree.Dispose();
                    tree = null;
                    NativeMethods.Respond(window, Cancel);
                }
            });
            return (result, ticks, gate.WorkerThread, gate.TimedOut, gate.ScannedBeforeRelease, childVisible);
        }
        finally
        {
            gate.Release();
            tree?.Dispose();
        }
    }

    /// <summary>Creates an expanded tree with controlled watch and snapshot operations.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="gate">The controlled operations.</param>
    /// <returns>The tree, view and owner-thread pump.</returns>
    private static (IDisposable Tree, nint View, MethodInfo Pump) CreateWatchTree(nint window, string root, WatchSetupGate gate)
    {
        var framework = typeof(FileDialog).Assembly;
        var treeType = framework.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var readerType = framework.GetType("Microsoft.Win32.GtkFolderSnapshotReader", throwOnError: true)!;
        var read = typeof(WatchSetupGate).GetMethod(nameof(WatchSetupGate.Read), BindingFlags.Instance | BindingFlags.Public)!;
        var reader = Delegate.CreateDelegate(readerType, gate, read);
        Func<string, FileSystemWatcher> factory = gate.Create;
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

    /// <summary>Gates watcher creation and records snapshot ordering.</summary>
    /// <param name="root">The watched root.</param>
    /// <param name="child">The snapshot child.</param>
    /// <param name="ownerThread">The GTK thread.</param>
    private sealed class WatchSetupGate(string root, string child, int ownerThread) : IDisposable
    {
        /// <summary>Whether the controlled setup can continue.</summary>
        private int _released;

        /// <summary>Whether setup has started.</summary>
        private int _started;

        /// <summary>Whether the gated portion has finished.</summary>
        private int _finished;

        /// <summary>Whether setup ran off the owner thread.</summary>
        private int _workerThread;

        /// <summary>Whether the independent watchdog elapsed.</summary>
        private int _timedOut;

        /// <summary>Whether a snapshot started before release.</summary>
        private int _scannedBeforeRelease;

        /// <summary>Gets whether setup has started.</summary>
        internal bool Started => Volatile.Read(ref _started) != 0;

        /// <summary>Gets whether the gate was released.</summary>
        internal bool Released => Volatile.Read(ref _released) != 0;

        /// <summary>Gets whether setup ran on a worker.</summary>
        internal bool WorkerThread => Volatile.Read(ref _workerThread) != 0;

        /// <summary>Gets whether the watchdog elapsed.</summary>
        internal bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <summary>Gets whether a snapshot preceded release.</summary>
        internal bool ScannedBeforeRelease => Volatile.Read(ref _scannedBeforeRelease) != 0;

        /// <inheritdoc />
        public void Dispose()
        {
            Release();
            if (!Started)
            {
                return;
            }

            _ = SpinWait.SpinUntil(() => Volatile.Read(ref _finished) != 0, TimeSpan.FromSeconds(BlockedTimeoutSeconds));
        }

        /// <summary>Returns the fixture child and detects reads before setup is released.</summary>
        /// <param name="folder">The folder to read.</param>
        /// <param name="showHidden">Whether hidden entries are requested.</param>
        /// <param name="paths">The resulting paths.</param>
        /// <param name="hasLinks">Whether links were found.</param>
        /// <returns>Whether reading succeeded.</returns>
        public bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = showHidden;
            if (!Released)
            {
                Volatile.Write(ref _scannedBeforeRelease, 1);
            }

            paths = string.Equals(folder, root, StringComparison.Ordinal) ? [child] : [];
            hasLinks = false;
            return true;
        }

        /// <summary>Releases the worker.</summary>
        internal void Release() => Volatile.Write(ref _released, 1);

        /// <summary>Creates a watcher after optionally waiting on the root gate.</summary>
        /// <param name="path">The watched directory.</param>
        /// <returns>The new watcher.</returns>
        internal FileSystemWatcher Create(string path)
        {
            if (string.Equals(path, root, StringComparison.Ordinal))
            {
                Volatile.Write(ref _workerThread, Environment.CurrentManagedThreadId != ownerThread ? 1 : 0);
                Volatile.Write(ref _started, 1);
                if (!SpinWait.SpinUntil(() => Released, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
                {
                    Volatile.Write(ref _timedOut, 1);
                }

                Volatile.Write(ref _finished, 1);
            }

            return new(path);
        }
    }
}
