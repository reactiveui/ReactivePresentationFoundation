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
    /// <summary>The maximum duration of the native watch-priority scenario.</summary>
    private const int WatchPriorityTimeoutMilliseconds = 30_000;

    /// <summary>Expands a child while a periodic parent identity bracket is blocked.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool Loaded, bool Blocked, bool Expanded, bool Visible, bool Ordered, bool Stable, bool TimedOut) ExerciseRootTreeWatchPriority(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "watch-priority-root")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(root, "child")).FullName;
        var grandchild = Directory.CreateDirectory(Path.Combine(child, "grandchild")).FullName;
        using var operations = new WatchPriorityOperations(parent, root, child, grandchild);
        using var probe = new WatchPriorityProbe(root, child, grandchild, operations);
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        var result = Drive(() => dialog.ShowDialog(), probe.Step, WatchPriorityTimeoutMilliseconds / TickMilliseconds);
        return (result, probe.Loaded, probe.Blocked, probe.Expanded, probe.Visible, operations.Ordered, probe.Stable, operations.TimedOut);
    }

    /// <summary>Checks the foreground preparation and the retired completion.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreeWatchPriority((bool? Result, bool Loaded, bool Blocked, bool Expanded, bool Visible, bool Ordered, bool Stable, bool TimedOut) observed)
    {
        await Assert.That(observed.Loaded).IsTrue();
        await Assert.That(observed.Blocked).IsTrue();
        await Assert.That(observed.Expanded).IsTrue();
        await Assert.That(observed.Visible).IsTrue();
        await Assert.That(observed.Ordered).IsTrue();
        await Assert.That(observed.Stable).IsTrue();
        await Assert.That(observed.TimedOut).IsFalse();
        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Creates a tree with controlled identity and snapshot operations.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="operations">The controlled operations.</param>
    /// <returns>The tree, view and owner-thread error pump.</returns>
    private static (IDisposable Tree, nint View, MethodInfo Pump) CreateWatchPriorityTree(nint window, string root, WatchPriorityOperations operations)
    {
        var framework = typeof(FileDialog).Assembly;
        var treeType = framework.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var snapshotType = framework.GetType("Microsoft.Win32.GtkFolderSnapshotReader", throwOnError: true)!;
        var identityReaderType = framework.GetType("Microsoft.Win32.GtkFolderIdentityReader", throwOnError: true)!;
        var identityType = framework.GetType("Microsoft.Win32.GtkFolderIdentity", throwOnError: true)!;
        var statusType = framework.GetType("Microsoft.Win32.GtkFolderIdentity+Status", throwOnError: true)!;
        var read = typeof(WatchPriorityOperations).GetMethod(nameof(WatchPriorityOperations.Read), BindingFlags.Instance | BindingFlags.Public)!;
        var identity = typeof(WatchPriorityOperations).GetMethod(nameof(WatchPriorityOperations.Identity), BindingFlags.Instance | BindingFlags.Public)!.MakeGenericMethod(identityType, statusType);
        var snapshotReader = Delegate.CreateDelegate(snapshotType, operations, read);
        var identityReader = Delegate.CreateDelegate(identityReaderType, operations, identity);
        Func<string, FileSystemWatcher> factory = static path => new(path);
        var chooser = FileChooser(window);
        var tree = (IDisposable)Activator.CreateInstance(treeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [chooser, root, false, snapshotReader, identityReader, factory], null)!;
        try
        {
            foreach (var field in new[] { "_folderRescanAt", "_linkRescanAt", "_identitySweepAt" })
            {
                treeType.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(tree, long.MaxValue);
            }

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

    /// <summary>Drives the watch-priority scenario on the GTK owner thread.</summary>
    /// <param name="root">The root directory.</param>
    /// <param name="child">The child to expand.</param>
    /// <param name="grandchild">The expected child entry.</param>
    /// <param name="operations">The controlled operations.</param>
    private sealed class WatchPriorityProbe(string root, string child, string grandchild, WatchPriorityOperations operations) : IDisposable
    {
        /// <summary>The interval for observing the released operation.</summary>
        private readonly Stopwatch _observation = new();

        /// <summary>The injected tree.</summary>
        private IDisposable? _tree;

        /// <summary>The GTK view.</summary>
        private nint _view;

        /// <summary>The owner-thread error pump.</summary>
        private MethodInfo? _pump;

        /// <summary>Gets whether the initial child and parent watch were ready.</summary>
        internal bool Loaded { get; private set; }

        /// <summary>Gets whether the periodic parent bracket was held.</summary>
        internal bool Blocked { get; private set; }

        /// <summary>Gets whether the child was expanded while blocked.</summary>
        internal bool Expanded { get; private set; }

        /// <summary>Gets whether its entry appeared before release.</summary>
        internal bool Visible { get; private set; }

        /// <summary>Gets whether the row survived the retired operation.</summary>
        internal bool Stable { get; private set; }

        /// <inheritdoc />
        public void Dispose()
        {
            operations.Release();
            _tree?.Dispose();
        }

        /// <summary>Advances the scenario from the GTK owner thread.</summary>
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
                (_tree, _view, _pump) = CreateWatchPriorityTree(window, root, operations);
            }

            _ = _pump!.Invoke(_tree, null);
            var type = _tree.GetType();
            if (Loaded)
            {
                type.GetField("_parentWatchAt", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_tree, long.MaxValue);
            }

            var watches = type.GetField("_watches", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
            var parent = Path.GetDirectoryName(root)!;
            if (TryStart(type, watches, parent) || TryExpand() || TryObserve(type))
            {
                return;
            }

            TryFinish(window);
        }

        /// <summary>Starts the blocked parent watch once the tree is ready.</summary>
        /// <param name="type">The tree type.</param>
        /// <param name="watches">The watch coordinator.</param>
        /// <param name="parent">The root's parent directory.</param>
        /// <returns>Whether the scenario advanced.</returns>
        private bool TryStart(Type type, object watches, string parent)
        {
            if (Loaded || TreeRowFolder(_view, "0:0") != child ||
                !(bool)type.GetField("_parentWatched", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)! ||
                (bool)watches.GetType().GetMethod("IsPending", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(watches, [parent])!)
            {
                return false;
            }

            Loaded = true;
            type.GetField("_parentWatchAt", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_tree, long.MaxValue);
            operations.Arm();
            var monitor = type.GetField("_monitor", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
            _ = watches.GetType().GetMethod("Request", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(watches, [parent, monitor, true]);
            return true;
        }

        /// <summary>Expands the child when the parent watch has blocked.</summary>
        /// <returns>Whether the scenario advanced.</returns>
        private bool TryExpand()
        {
            if (!Loaded || !operations.Started || Expanded)
            {
                return false;
            }

            Blocked = !operations.TimedOut;
            ExpandPriorityRow(_view, "0:0");
            Expanded = true;
            return true;
        }

        /// <summary>Releases the blocked operation when the child entry is visible.</summary>
        /// <param name="type">The tree type.</param>
        /// <returns>Whether the scenario advanced.</returns>
        private bool TryObserve(Type type)
        {
            if (!Expanded || Visible || operations.TimedOut || TreeRowFolder(_view, "0:0:0") != grandchild)
            {
                return false;
            }

            Visible = true;
            operations.Release();
            operations.QueueSentinels(type.Assembly);
            _observation.Start();
            return true;
        }

        /// <summary>Checks that the child survives the retired operation.</summary>
        /// <param name="window">The chooser.</param>
        private void TryFinish(nint window)
        {
            if (!Visible || !operations.Finished || !operations.SentinelsStarted || _observation.Elapsed < TimeSpan.FromSeconds(1))
            {
                return;
            }

            Stable = TreeRowFolder(_view, "0:0:0") == grandchild && !operations.StaleCallback;
            _tree!.Dispose();
            _tree = null;
            NativeMethods.Respond(window, Cancel);
        }
    }

    /// <summary>Holds one periodic parent identity call and records replacement brackets.</summary>
    /// <param name="parent">The watched root parent.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="child">The child to expand.</param>
    /// <param name="grandchild">The child's snapshot entry.</param>
    private sealed class WatchPriorityOperations(string parent, string root, string child, string grandchild) : IDisposable
    {
        /// <summary>The number of periodic workers occupied by sentinels.</summary>
        private const int PeriodicWorkerCount = 2;

        /// <summary>The identity samples needed to complete a bracket.</summary>
        private const int BracketSampleCount = 2;

        /// <summary>Whether the next parent identity call is gated.</summary>
        private int _armed;

        /// <summary>The held call's thread identifier.</summary>
        private int _blockedThread;

        /// <summary>Whether the held call has been released.</summary>
        private int _released;

        /// <summary>Whether the held call has exited the gate.</summary>
        private int _finished;

        /// <summary>Whether the independent watchdog elapsed.</summary>
        private int _timedOut;

        /// <summary>Parent identity samples outside the held call.</summary>
        private int _parentSamples;

        /// <summary>Child identity samples after arming.</summary>
        private int _childSamples;

        /// <summary>Whether a child snapshot preceded the completed brackets.</summary>
        private int _unordered;

        /// <summary>Whether the retired worker made another identity call.</summary>
        private int _staleCallback;

        /// <summary>The number of periodic lane sentinels that started.</summary>
        private int _sentinelsStarted;

        /// <summary>Whether the periodic sentinels may exit.</summary>
        private int _sentinelsReleased;

        /// <summary>The number of periodic sentinels that finished.</summary>
        private int _sentinelsFinished;

        /// <summary>Gets whether the periodic call entered the gate.</summary>
        internal bool Started => Volatile.Read(ref _blockedThread) != 0;

        /// <summary>Gets whether the held call exited the gate.</summary>
        internal bool Finished => Volatile.Read(ref _finished) != 0;

        /// <summary>Gets whether the watchdog elapsed.</summary>
        internal bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <summary>Gets whether a retired worker called identity again.</summary>
        internal bool StaleCallback => Volatile.Read(ref _staleCallback) != 0;

        /// <summary>Gets whether both periodic workers reached the sentinel barrier.</summary>
        internal bool SentinelsStarted => Volatile.Read(ref _sentinelsStarted) == PeriodicWorkerCount;

        /// <summary>Gets whether the child scan followed both replacement brackets.</summary>
        internal bool Ordered => Volatile.Read(ref _unordered) == 0 && Volatile.Read(ref _parentSamples) >= BracketSampleCount && Volatile.Read(ref _childSamples) >= BracketSampleCount;

        /// <inheritdoc />
        public void Dispose()
        {
            Release();
            Volatile.Write(ref _sentinelsReleased, 1);
            if (Started)
            {
                _ = SpinWait.SpinUntil(() => Finished, TimeSpan.FromSeconds(BlockedTimeoutSeconds));
            }

            var started = Volatile.Read(ref _sentinelsStarted);
            _ = SpinWait.SpinUntil(() => Volatile.Read(ref _sentinelsFinished) >= started, TimeSpan.FromSeconds(BlockedTimeoutSeconds));
        }

        /// <summary>Returns a stable supported identity, blocking just the first armed parent call.</summary>
        /// <typeparam name="TIdentity">The runtime identity structure.</typeparam>
        /// <typeparam name="TStatus">The runtime status enumeration.</typeparam>
        /// <param name="folder">The requested folder.</param>
        /// <param name="identity">The stable identity.</param>
        /// <returns>The available status.</returns>
        public TStatus Identity<TIdentity, TStatus>(string folder, out TIdentity identity)
        {
            identity = default!;
            if (Volatile.Read(ref _armed) != 0)
            {
                var thread = Environment.CurrentManagedThreadId;
                if (string.Equals(folder, parent, StringComparison.Ordinal))
                {
                    SampleParent(thread);
                }
                else if (string.Equals(folder, child, StringComparison.Ordinal))
                {
                    _ = Interlocked.Increment(ref _childSamples);
                }
            }

            return (TStatus)Enum.ToObject(typeof(TStatus), 0);
        }

        /// <summary>Returns fixture entries and verifies watcher preparations precede the child snapshot.</summary>
        /// <param name="folder">The requested folder.</param>
        /// <param name="showHidden">Whether hidden entries are requested.</param>
        /// <param name="paths">The returned entries.</param>
        /// <param name="hasLinks">Whether links were found.</param>
        /// <returns>Whether enumeration succeeded.</returns>
        public bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = showHidden;
            if (string.Equals(folder, child, StringComparison.Ordinal) &&
                (Volatile.Read(ref _parentSamples) < BracketSampleCount || Volatile.Read(ref _childSamples) < BracketSampleCount))
            {
                Volatile.Write(ref _unordered, 1);
            }

            paths = GetPaths(folder);
            hasLinks = false;
            return true;
        }

        /// <summary>Arms the periodic parent gate.</summary>
        internal void Arm() => Volatile.Write(ref _armed, 1);

        /// <summary>Releases the periodic parent gate.</summary>
        internal void Release() => Volatile.Write(ref _released, 1);

        /// <summary>Queues two barriers behind the retired work in the framework's periodic lane.</summary>
        /// <param name="framework">The framework assembly owning the executor.</param>
        internal void QueueSentinels(Assembly framework)
        {
            var executor = framework.GetType("Microsoft.Win32.GtkFolderWatchExecutor", throwOnError: true)!;
            var enqueue = executor.GetMethod("Enqueue", BindingFlags.Static | BindingFlags.NonPublic)!;
            Action sentinel = Sentinel;
            _ = enqueue.Invoke(null, [sentinel, true]);
            _ = enqueue.Invoke(null, [sentinel, true]);
        }

        /// <summary>Returns the fixture entries for a folder.</summary>
        /// <param name="folder">The requested folder.</param>
        /// <returns>The fixture entries.</returns>
        private string[] GetPaths(string folder)
        {
            if (string.Equals(folder, root, StringComparison.Ordinal))
            {
                return [child];
            }

            return string.Equals(folder, child, StringComparison.Ordinal) ? [grandchild] : [];
        }

        /// <summary>Records or holds a parent identity sample.</summary>
        /// <param name="thread">The sampling thread identifier.</param>
        private void SampleParent(int thread)
        {
            if (Interlocked.CompareExchange(ref _blockedThread, thread, 0) == 0)
            {
                if (!SpinWait.SpinUntil(() => Volatile.Read(ref _released) != 0, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
                {
                    Volatile.Write(ref _timedOut, 1);
                }

                Volatile.Write(ref _finished, 1);
            }
            else if (thread == Volatile.Read(ref _blockedThread))
            {
                Volatile.Write(ref _staleCallback, 1);
            }
            else
            {
                _ = Interlocked.Increment(ref _parentSamples);
            }
        }

        /// <summary>Occupies a periodic worker until the probe has observed both workers.</summary>
        private void Sentinel()
        {
            _ = Interlocked.Increment(ref _sentinelsStarted);
            if (!SpinWait.SpinUntil(() => Volatile.Read(ref _sentinelsReleased) != 0, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
            {
                Volatile.Write(ref _timedOut, 1);
            }

            _ = Interlocked.Increment(ref _sentinelsFinished);
        }
    }
}
