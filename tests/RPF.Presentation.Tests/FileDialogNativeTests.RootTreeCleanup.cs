// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that a blocked watcher cleanup does not block a GTK chooser.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedRootCleanup()
    {
        var root = Directory.CreateTempSubdirectory("rpf-root-cleanup-");
        try
        {
            var observed = ExerciseRootCleanup(root.FullName);
            await Assert.That(observed.Result).IsFalse();
            await Assert.That(observed.ResponsiveTicks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(observed.WorkerThread).IsTrue();
            await Assert.That(observed.TimedOut).IsFalse();
            await Assert.That(ExerciseCleanupFailure(root.FullName)).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks that a worker cleanup failure reaches the live GTK owner.</summary>
    /// <param name="root">The temporary root.</param>
    /// <returns>Whether the original exception was observed.</returns>
    private static bool ExerciseCleanupFailure(string root)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        var expected = new InvalidOperationException("watch cleanup failed");
        IDisposable? tree = null;
        MethodInfo? pump = null;
        var observed = false;
        try
        {
            _ = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (observed || message || tick < SelectionTick || CurrentFolder(window) != root)
                {
                    return;
                }

                if (tree is null)
                {
                    var treeType = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
                    tree = (IDisposable)Activator.CreateInstance(treeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [FileChooser(window), root, false, null], null)!;
                    pump = treeType.GetMethod("ThrowIfFailed", BindingFlags.Instance | BindingFlags.NonPublic)!;
                    _ = treeType.GetMethod("RetireWatchers", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(tree, [new ThrowingCleanup(expected)]);
                }

                try
                {
                    _ = pump!.Invoke(tree, null);
                }
                catch (TargetInvocationException exception) when (ReferenceEquals(exception.InnerException, expected))
                {
                    observed = true;
                    tree.Dispose();
                    tree = null;
                    NativeMethods.Respond(window, Cancel);
                }
            });
            return observed;
        }
        finally
        {
            tree?.Dispose();
        }
    }

    /// <summary>Disposes a tree while its watcher cleanup is held on a worker.</summary>
    /// <param name="root">The temporary root.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, int ResponsiveTicks, bool WorkerThread, bool TimedOut) ExerciseRootCleanup(string root)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        using var gate = new CleanupGate(Environment.CurrentManagedThreadId);
        IDisposable? tree = null;
        var disposed = false;
        var ticks = 0;
        try
        {
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick || CurrentFolder(window) != root)
                {
                    return;
                }

                if (!disposed)
                {
                    tree ??= CreateCleanupTree(window, root, gate);
                    var treeType = tree.GetType();
                    _ = treeType.GetMethod("ThrowIfFailed", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(tree, null);
                    var watches = treeType.GetField("_watches", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tree)!;
                    var pending = (bool)watches.GetType().GetMethod("IsPending", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(watches, [root])!;
                    if (gate.Expected && !pending)
                    {
                        tree.Dispose();
                        tree = null;
                        disposed = true;
                    }
                }

                if (gate.Started && !gate.Released)
                {
                    ticks++;
                    if (ticks >= BlockedResponsiveTicks)
                    {
                        gate.Release();
                    }
                }
                else if (gate.Finished)
                {
                    NativeMethods.Respond(window, Cancel);
                }
            });
            return (result, ticks, gate.WorkerThread, gate.TimedOut);
        }
        finally
        {
            gate.Release();
            tree?.Dispose();
        }
    }

    /// <summary>Creates a tree with an injected watcher that blocks during cleanup.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="gate">The controlled cleanup gate.</param>
    /// <returns>The tree owned by the GTK thread.</returns>
    private static IDisposable CreateCleanupTree(nint window, string root, CleanupGate gate)
    {
        var assembly = typeof(FileDialog).Assembly;
        var treeType = assembly.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var monitorType = assembly.GetType("Microsoft.Win32.GtkFolderRootMonitor", throwOnError: true)!;
        var tree = (IDisposable)Activator.CreateInstance(treeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [FileChooser(window), root, false, null], null)!;
        try
        {
            var monitorField = treeType.GetField("_monitor", BindingFlags.Instance | BindingFlags.NonPublic)!;
            ((IDisposable)monitorField.GetValue(tree)!).Dispose();
            var invalidate = treeType.GetMethod("InvalidateFolder", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Action<string?>>(tree);
            var schedule = treeType.GetMethod("RetireWatchers", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Action<IDisposable>>(tree);
            Func<string, FileSystemWatcher> factory = gate.Create;
            var monitor = Activator.CreateInstance(monitorType, BindingFlags.Instance | BindingFlags.NonPublic, null, [invalidate, factory, schedule], null)!;
            monitorField.SetValue(tree, monitor);
            _ = treeType.GetMethod("ProcessFolder", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(tree, [root, false]);
            return tree;
        }
        catch
        {
            tree.Dispose();
            throw;
        }
    }

    /// <summary>Reports a specified error when cleanup runs.</summary>
    /// <param name="exception">The failure to report.</param>
    private sealed class ThrowingCleanup(Exception exception) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose() => ExceptionDispatchInfo.Capture(exception).Throw();
    }

    /// <summary>Controls a watcher that can block its cleanup.</summary>
    /// <param name="ownerThread">The GTK thread identifier.</param>
    private sealed class CleanupGate(int ownerThread) : IDisposable
    {
        /// <summary>Allows the worker to finish.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Whether cleanup started.</summary>
        private int _started;

        /// <summary>Whether cleanup completed.</summary>
        private int _finished;

        /// <summary>Whether cleanup ran on a worker.</summary>
        private int _workerThread;

        /// <summary>Whether the watchdog elapsed.</summary>
        private int _timedOut;

        /// <summary>Whether a watcher was created and needs cleanup.</summary>
        private int _expected;

        /// <summary>Gets whether cleanup has started.</summary>
        internal bool Started => Volatile.Read(ref _started) != 0;

        /// <summary>Gets whether the controlled watcher has been created.</summary>
        internal bool Expected => Volatile.Read(ref _expected) != 0;

        /// <summary>Gets whether cleanup finished.</summary>
        internal bool Finished => Volatile.Read(ref _finished) != 0;

        /// <summary>Gets whether the gate has been released.</summary>
        internal bool Released => _release.IsSet;

        /// <summary>Gets whether cleanup ran off the owner thread.</summary>
        internal bool WorkerThread => Volatile.Read(ref _workerThread) != 0;

        /// <summary>Gets whether the watchdog elapsed.</summary>
        internal bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <inheritdoc />
        public void Dispose()
        {
            _release.Set();
            if (Volatile.Read(ref _expected) != 0 && !SpinWait.SpinUntil(() => Finished, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
            {
                return;
            }

            _release.Dispose();
        }

        /// <summary>Creates the controlled watcher.</summary>
        /// <param name="path">The watched directory.</param>
        /// <returns>A watcher with gated cleanup.</returns>
        internal FileSystemWatcher Create(string path)
        {
            Volatile.Write(ref _expected, 1);
            return new CleanupWatcher(path, this);
        }

        /// <summary>Releases the blocked worker.</summary>
        internal void Release() => _release.Set();

        /// <summary>Waits for the GTK thread or a watchdog.</summary>
        private void Wait()
        {
            Volatile.Write(ref _workerThread, Environment.CurrentManagedThreadId != ownerThread ? 1 : 0);
            Volatile.Write(ref _started, 1);
            if (_release.Wait(TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
            {
                return;
            }

            Volatile.Write(ref _timedOut, 1);
        }

        /// <summary>Records completion of watcher cleanup.</summary>
        private void Finish() => Volatile.Write(ref _finished, 1);

        /// <summary>A watcher whose deterministic cleanup waits on the gate.</summary>
        /// <param name="path">The watched directory.</param>
        /// <param name="gate">The cleanup controller.</param>
        private sealed class CleanupWatcher(string path, CleanupGate gate) : FileSystemWatcher(path)
        {
            /// <inheritdoc />
            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    gate.Wait();
                }

                base.Dispose(disposing);
                if (!disposing)
                {
                    return;
                }

                gate.Finish();
            }
        }
    }
}
