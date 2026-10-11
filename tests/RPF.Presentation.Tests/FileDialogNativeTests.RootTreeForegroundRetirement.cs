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
    /// <summary>The held foreground read and its single replacement.</summary>
    private const int ExpectedRetirementReads = 2;

    /// <summary>Retires a held foreground read through unsupported identity fallback.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool Loaded, bool Held, bool Queued, bool Updated, bool TimedOut, int Reads) ExerciseRootTreeForegroundRetirement(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "foreground-retirement-root")).FullName;
        var oldChild = Directory.CreateDirectory(Path.Combine(root, "old")).FullName;
        var newChild = Directory.CreateDirectory(Path.Combine(root, "new")).FullName;
        using var reader = new ForegroundRetirementReader(root, oldChild, newChild);
        using var probe = new ForegroundRetirementProbe(root, oldChild, newChild, reader);
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        var result = Drive(() => dialog.ShowDialog(), probe.Step, PeriodicRefreshTimeoutTicks);
        return (result, probe.Loaded, probe.Held, probe.Queued, probe.Updated, reader.TimedOut, reader.Reads);
    }

    /// <summary>Checks that the retired foreground scan has exactly one replacement.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreeForegroundRetirement((bool? Result, bool Loaded, bool Held, bool Queued, bool Updated, bool TimedOut, int Reads) observed)
    {
        await Assert.That(observed.Loaded).IsTrue();
        await Assert.That(observed.Held).IsTrue();
        await Assert.That(observed.Queued).IsTrue();
        await Assert.That(observed.Updated).IsTrue();
        await Assert.That(observed.TimedOut).IsFalse();
        await Assert.That(observed.Reads).IsEqualTo(ExpectedRetirementReads);
        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Creates a tree with an unsupported identity reader and controlled snapshots.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="root">The root directory.</param>
    /// <param name="reader">The controlled snapshot reader.</param>
    /// <returns>The tree, view and owner-thread error pump.</returns>
    private static (IDisposable Tree, nint View, MethodInfo Pump) CreateForegroundRetirementTree(nint window, string root, ForegroundRetirementReader reader)
    {
        var framework = typeof(FileDialog).Assembly;
        var treeType = framework.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var snapshotType = framework.GetType("Microsoft.Win32.GtkFolderSnapshotReader", throwOnError: true)!;
        var identityReaderType = framework.GetType("Microsoft.Win32.GtkFolderIdentityReader", throwOnError: true)!;
        var identityType = framework.GetType("Microsoft.Win32.GtkFolderIdentity", throwOnError: true)!;
        var statusType = framework.GetType("Microsoft.Win32.GtkFolderIdentity+Status", throwOnError: true)!;
        var read = typeof(ForegroundRetirementReader).GetMethod(nameof(ForegroundRetirementReader.Read), BindingFlags.Instance | BindingFlags.Public)!;
        var snapshotReader = Delegate.CreateDelegate(snapshotType, reader, read);
        var identity = typeof(FileDialogNativeTests).GetMethod(nameof(UnsupportedPriorityIdentity), BindingFlags.Static | BindingFlags.NonPublic)!.MakeGenericMethod(identityType, statusType);
        var identityReader = Delegate.CreateDelegate(identityReaderType, identity);
        Func<string, FileSystemWatcher> factory = static path => new(path);
        var chooser = FileChooser(window);
        var tree = (IDisposable)Activator.CreateInstance(treeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [chooser, root, false, snapshotReader, identityReader, factory], null)!;
        try
        {
            treeType.GetField("_folderRescanAt", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(tree, long.MaxValue);
            treeType.GetField("_linkRescanAt", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(tree, long.MaxValue);
            treeType.GetField("_identitySweepAt", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(tree, long.MaxValue);
            var widget = (nint)treeType.GetProperty("Widget", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tree)!;
            var view = FindRootTree(widget);
            if (view == 0)
            {
                throw new InvalidOperationException("The injected GTK folder tree was not created.");
            }

            ExpandPriorityRow(view, "0");
            return (tree, view, treeType.GetMethod("ThrowIfFailed", BindingFlags.Instance | BindingFlags.NonPublic)!);
        }
        catch
        {
            tree.Dispose();
            throw;
        }
    }

    /// <summary>Drives the tree through foreground retirement and replacement.</summary>
    /// <param name="root">The root directory.</param>
    /// <param name="oldChild">The original row.</param>
    /// <param name="newChild">The replacement row.</param>
    /// <param name="reader">The controlled reader.</param>
    private sealed class ForegroundRetirementProbe(string root, string oldChild, string newChild, ForegroundRetirementReader reader) : IDisposable
    {
        /// <summary>The injected tree.</summary>
        private IDisposable? _tree;

        /// <summary>The owner-thread error pump.</summary>
        private MethodInfo? _pump;

        /// <summary>The GTK view.</summary>
        private nint _view;

        /// <summary>Whether the single fallback has been requested.</summary>
        private bool _fallbackRequested;

        /// <summary>Gets whether the initial row and watch were ready.</summary>
        internal bool Loaded { get; private set; }

        /// <summary>Gets whether the foreground read was held before fallback.</summary>
        internal bool Held { get; private set; }

        /// <summary>Gets whether its replacement was queued before release.</summary>
        internal bool Queued { get; private set; }

        /// <summary>Gets whether the replacement row appeared.</summary>
        internal bool Updated { get; private set; }

        /// <inheritdoc />
        public void Dispose()
        {
            reader.Release();
            _tree?.Dispose();
        }

        /// <summary>Advances the scenario on the GTK owner thread.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            if (_tree is null)
            {
                (_tree, _view, _pump) = CreateForegroundRetirementTree(window, root, reader);
            }

            var type = _tree.GetType();
            var sweep = type.GetField("_identitySweepAt", BindingFlags.Instance | BindingFlags.NonPublic)!;
            if (!_fallbackRequested || (long)sweep.GetValue(_tree)! > 0)
            {
                sweep.SetValue(_tree, long.MaxValue);
            }

            _ = _pump!.Invoke(_tree, null);
            Advance(type, sweep, window);
        }

        /// <summary>Advances the retirement stages.</summary>
        /// <param name="type">The tree type.</param>
        /// <param name="sweep">The identity sweep deadline.</param>
        /// <param name="window">The chooser.</param>
        private void Advance(Type type, FieldInfo sweep, nint window)
        {
            if (!Loaded && InitialStateReady(type))
            {
                Loaded = true;
                reader.Arm();
                _ = type.GetMethod("QueueDirty", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_tree, [root, (byte)0]);
            }
            else if (Loaded && reader.Started && !_fallbackRequested)
            {
                Held = !reader.TimedOut;
                _fallbackRequested = true;
                sweep.SetValue(_tree, 0L);
            }
            else if (_fallbackRequested)
            {
                AdvanceAfterFallback(type, sweep, window);
            }
        }

        /// <summary>Releases the old read and observes its replacement.</summary>
        /// <param name="type">The tree type.</param>
        /// <param name="sweep">The identity sweep deadline.</param>
        /// <param name="window">The chooser.</param>
        private void AdvanceAfterFallback(Type type, FieldInfo sweep, nint window)
        {
            if (!Queued && HasQueuedForeground(type))
            {
                Queued = true;
                sweep.SetValue(_tree, long.MaxValue);
                reader.Release();
            }
            else if (Queued && TreeRowFolder(_view, "0:0") == newChild)
            {
                CompleteWhenQuiescent(type, window);
            }
        }

        /// <summary>Checks the initial row and identity/watch state.</summary>
        /// <param name="type">The tree type.</param>
        /// <returns>Whether the probe can arm the foreground read.</returns>
        private bool InitialStateReady(Type type) =>
            TreeRowFolder(_view, "0:0") == oldChild &&
            (bool)type.GetField("_identityUnsupported", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)! &&
            (bool)type.GetField("_parentWatched", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;

        /// <summary>Closes the chooser after the replacement has drained.</summary>
        /// <param name="type">The tree type.</param>
        /// <param name="window">The chooser.</param>
        private void CompleteWhenQuiescent(Type type, nint window)
        {
            Updated = true;
            if (!IsQuiescent(type))
            {
                return;
            }

            _tree!.Dispose();
            _tree = null;
            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Checks the scheduler's synchronized foreground queue.</summary>
        /// <param name="type">The tree type.</param>
        /// <returns>Whether the replacement has been queued.</returns>
        private bool HasQueuedForeground(Type type)
        {
            var scheduler = type.GetField("_snapshots", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
            return (bool)scheduler.GetType().GetMethod(nameof(GtkFolderSnapshotScheduler.HasQueuedForeground), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(scheduler, [root])!;
        }

        /// <summary>Checks that no replacement or watch preparation remains in flight.</summary>
        /// <param name="type">The tree type.</param>
        /// <returns>Whether the tree has drained the scenario's work.</returns>
        private bool IsQuiescent(Type type)
        {
            var dirty = (System.Collections.IDictionary)type.GetField("_dirty", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
            var pending = (System.Collections.IDictionary)type.GetField("_snapshotPending", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
            var deferred = (System.Collections.IDictionary)type.GetField("_deferredSnapshotRequests", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
            var watches = type.GetField("_watches", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
            var isPending = watches.GetType().GetMethod("IsPending", BindingFlags.Instance | BindingFlags.NonPublic)!;
            if (dirty.Contains(root) || pending.Contains(root) || deferred.Contains(root) ||
                (bool)isPending.Invoke(watches, [root])! || (bool)isPending.Invoke(watches, [Path.GetDirectoryName(root)!])!)
            {
                return false;
            }

            var scheduler = type.GetField("_snapshots", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
            var schedulerType = scheduler.GetType();
            var gate = (Lock)schedulerType.GetField("_gate", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scheduler)!;
            lock (gate)
            {
                var active = (System.Collections.IDictionary)schedulerType.GetField("_active", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scheduler)!;
                var queued = (System.Collections.IDictionary)schedulerType.GetField("_queued", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scheduler)!;
                return !active.Contains(root) && !queued.Contains(root);
            }
        }
    }

    /// <summary>Holds the first armed read and records replacement reads.</summary>
    /// <param name="root">The root directory.</param>
    /// <param name="oldChild">The original row.</param>
    /// <param name="newChild">The replacement row.</param>
    private sealed class ForegroundRetirementReader(string root, string oldChild, string newChild) : IDisposable
    {
        /// <summary>Whether the next root read is controlled.</summary>
        private int _armed;

        /// <summary>The number of controlled root reads.</summary>
        private int _reads;

        /// <summary>Whether the held read was released.</summary>
        private int _released;

        /// <summary>Whether the held read exited.</summary>
        private int _finished;

        /// <summary>Whether the independent watchdog elapsed.</summary>
        private int _timedOut;

        /// <summary>Gets whether the first controlled read began.</summary>
        internal bool Started => Volatile.Read(ref _reads) > 0;

        /// <summary>Gets the number of controlled root reads.</summary>
        internal int Reads => Volatile.Read(ref _reads);

        /// <summary>Gets whether the watchdog elapsed.</summary>
        internal bool TimedOut => Volatile.Read(ref _timedOut) != 0;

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

        /// <summary>Reads the initial row or the controlled replacement row.</summary>
        /// <param name="folder">The requested directory.</param>
        /// <param name="showHidden">Whether hidden entries are included.</param>
        /// <param name="paths">The resulting paths.</param>
        /// <param name="hasLinks">Whether links were found.</param>
        /// <returns>Whether enumeration succeeded.</returns>
        public bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = showHidden;
            var read = string.Equals(folder, root, StringComparison.Ordinal) && Volatile.Read(ref _armed) != 0
                ? Interlocked.Increment(ref _reads)
                : 0;
            if (read == 1)
            {
                if (!SpinWait.SpinUntil(() => Volatile.Read(ref _released) != 0, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
                {
                    Volatile.Write(ref _timedOut, 1);
                }

                Volatile.Write(ref _finished, 1);
            }

            paths = string.Equals(folder, root, StringComparison.Ordinal) ? [read > 1 ? newChild : oldChild] : [];
            hasLinks = false;
            return true;
        }

        /// <summary>Arms the foreground read gate.</summary>
        internal void Arm() => Volatile.Write(ref _armed, 1);

        /// <summary>Releases the held read.</summary>
        internal void Release() => Volatile.Write(ref _released, 1);
    }
}
