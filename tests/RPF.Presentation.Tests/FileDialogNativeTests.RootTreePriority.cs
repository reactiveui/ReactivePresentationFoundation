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
    /// <summary>Exercises a user expansion while two periodic reads are blocked.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool Loaded, bool Blocked, bool Expanded, bool ChildLoaded, bool TimedOut) ExerciseRootTreePriority(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "priority-root")).FullName;
        var first = Directory.CreateDirectory(Path.Combine(root, "first")).FullName;
        var second = Directory.CreateDirectory(Path.Combine(root, "second")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(root, "third")).FullName;
        var firstEntry = Directory.CreateDirectory(Path.Combine(first, "entry")).FullName;
        var secondEntry = Directory.CreateDirectory(Path.Combine(second, "entry")).FullName;
        var grandchild = Directory.CreateDirectory(Path.Combine(child, "grandchild")).FullName;
        using var reader = new PrioritySnapshot(root, first, second, child, firstEntry, secondEntry, grandchild);
        using var probe = new PriorityProbe(root, first, second, child, (firstEntry, secondEntry, grandchild), reader);
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        var result = Drive(
            () => dialog.ShowDialog(),
            probe.Step,
            PeriodicRefreshTimeoutTicks);
        return (result, probe.Loaded, probe.Blocked, probe.Expanded, probe.ChildLoaded, reader.TimedOut);
    }

    /// <summary>Expands a visible GTK tree row.</summary>
    /// <param name="view">The tree view.</param>
    /// <param name="row">The row path.</param>
    private static void ExpandPriorityRow(nint view, string row)
    {
        var path = NativeMethods.TreePath(row);
        try
        {
            _ = NativeMethods.ExpandTreeRow(view, path, 0);
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }
    }

    /// <summary>Creates an expanded tree using a controlled reader and quiet real watchers.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="snapshot">The controlled reader.</param>
    /// <returns>The tree, view, and owner-thread pump.</returns>
    private static (IDisposable Tree, nint View, MethodInfo Pump) CreatePriorityTree(nint window, string root, PrioritySnapshot snapshot)
    {
        var framework = typeof(FileDialog).Assembly;
        var treeType = framework.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var readerType = framework.GetType("Microsoft.Win32.GtkFolderSnapshotReader", throwOnError: true)!;
        var read = typeof(PrioritySnapshot).GetMethod(nameof(PrioritySnapshot.Read), BindingFlags.Instance | BindingFlags.Public)!;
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

            ExpandPriorityRow(view, "0");

            return (tree, view, treeType.GetMethod("ThrowIfFailed", BindingFlags.Instance | BindingFlags.NonPublic)!);
        }
        catch
        {
            tree.Dispose();
            throw;
        }
    }

    /// <summary>Checks that the expanded child loaded before the periodic reads were released.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreePriority((bool? Result, bool Loaded, bool Blocked, bool Expanded, bool ChildLoaded, bool TimedOut) observed)
    {
        await Assert.That(observed.Loaded).IsTrue();
        await Assert.That(observed.Blocked).IsTrue();
        await Assert.That(observed.Expanded).IsTrue();
        await Assert.That(observed.ChildLoaded).IsTrue();
        await Assert.That(observed.TimedOut).IsFalse();
        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Drives the GTK tree while two periodic reads are held.</summary>
    /// <param name="root">The root folder.</param>
    /// <param name="first">The first child.</param>
    /// <param name="second">The second child.</param>
    /// <param name="child">The child to expand under load.</param>
    /// <param name="entries">The entries for the three children.</param>
    /// <param name="reader">The controlled reader.</param>
    private sealed class PriorityProbe(string root, string first, string second, string child, (string First, string Second, string Third) entries, PrioritySnapshot reader) : IDisposable
    {
        /// <summary>The initial settle timer.</summary>
        private readonly Stopwatch _settled = new();

        /// <summary>The injected tree.</summary>
        private IDisposable? _tree;

        /// <summary>The owner-thread error pump.</summary>
        private MethodInfo? _pump;

        /// <summary>The GTK tree view.</summary>
        private nint _view;

        /// <summary>Whether the initial two children were expanded.</summary>
        private bool _initialExpansion;

        /// <summary>Gets whether the first two snapshots loaded.</summary>
        internal bool Loaded { get; private set; }

        /// <summary>Gets whether both reads were blocked before expansion.</summary>
        internal bool Blocked { get; private set; }

        /// <summary>Gets whether the third child was expanded.</summary>
        internal bool Expanded { get; private set; }

        /// <summary>Gets whether the third child's entry appeared while blocked.</summary>
        internal bool ChildLoaded { get; private set; }

        /// <inheritdoc />
        public void Dispose()
        {
            reader.Release();
            _tree?.Dispose();
        }

        /// <summary>Advances the probe on the GTK thread.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The current automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            if (_tree is null)
            {
                (_tree, _view, _pump) = CreatePriorityTree(window, root, reader);
            }

            _ = _pump!.Invoke(_tree, null);
            Advance(window);
        }

        /// <summary>Processes one visible tree state.</summary>
        /// <param name="window">The chooser window.</param>
        private void Advance(nint window)
        {
            if (AdvanceInitial())
            {
                return;
            }

            AdvanceBlocked(window);
        }

        /// <summary>Expands the initial children and arms the read gate.</summary>
        /// <returns>Whether the initial phase consumed this tick.</returns>
        private bool AdvanceInitial()
        {
            if (!_initialExpansion && InitialRowsVisible())
            {
                ExpandPriorityRow(_view, "0:0");
                ExpandPriorityRow(_view, "0:1");
                _initialExpansion = true;
            }
            else if (_initialExpansion && !Loaded && TreeRowFolder(_view, "0:0:0") == entries.First && TreeRowFolder(_view, "0:1:0") == entries.Second)
            {
                Loaded = true;
                _settled.Start();
            }
            else if (Loaded && !reader.Armed && _settled.Elapsed >= TimeSpan.FromSeconds(1))
            {
                reader.Arm();
            }

            return !reader.Armed;
        }

        /// <summary>Checks that all initial child rows are visible.</summary>
        /// <returns>Whether the expected rows are present.</returns>
        private bool InitialRowsVisible() => TreeRowFolder(_view, "0:0") == first && TreeRowFolder(_view, "0:1") == second && TreeRowFolder(_view, "0:2") == child;

        /// <summary>Expands the remaining child while both periodic reads are held.</summary>
        /// <param name="window">The chooser window.</param>
        private void AdvanceBlocked(nint window)
        {
            if (reader.Started && !Expanded)
            {
                Blocked = !reader.Released && !reader.TimedOut;
                ExpandPriorityRow(_view, "0:2");
                Expanded = true;
            }
            else if (Expanded && !reader.Released && !reader.TimedOut && TreeRowFolder(_view, "0:2:0") == entries.Third)
            {
                ChildLoaded = true;
                reader.Release();
                _tree!.Dispose();
                _tree = null;
                NativeMethods.Respond(window, Cancel);
            }
        }
    }

    /// <summary>Blocks two later reads while allowing a third child snapshot to complete.</summary>
    /// <param name="root">The root folder.</param>
    /// <param name="first">The first expanded child.</param>
    /// <param name="second">The second expanded child.</param>
    /// <param name="child">The child expanded while the reads are blocked.</param>
    /// <param name="firstEntry">The first child's entry.</param>
    /// <param name="secondEntry">The second child's entry.</param>
    /// <param name="grandchild">The child's snapshot entry.</param>
    private sealed class PrioritySnapshot(string root, string first, string second, string child, string firstEntry, string secondEntry, string grandchild) : IDisposable
    {
        /// <summary>The bit marking the second blocked read.</summary>
        private const int SecondFlag = 2;

        /// <summary>The bit mask for both blocked reads.</summary>
        private const int BothFlags = 3;

        /// <summary>Whether later child reads should block.</summary>
        private int _armed;

        /// <summary>Bit flags identifying the reads that entered the gate.</summary>
        private int _started;

        /// <summary>Whether the gate has been released.</summary>
        private int _released;

        /// <summary>The number of blocked reads that finished.</summary>
        private int _finished;

        /// <summary>Whether the watchdog elapsed.</summary>
        private int _timedOut;

        /// <summary>Gets whether the gate is armed.</summary>
        internal bool Armed => Volatile.Read(ref _armed) != 0;

        /// <summary>Gets whether both reads entered the gate.</summary>
        internal bool Started => Volatile.Read(ref _started) == BothFlags;

        /// <summary>Gets whether the gate was released.</summary>
        internal bool Released => Volatile.Read(ref _released) != 0;

        /// <summary>Gets whether the watchdog elapsed.</summary>
        internal bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <inheritdoc />
        public void Dispose()
        {
            Release();
            var started = Volatile.Read(ref _started);
            var expected = (started & 1) + ((started & SecondFlag) >> 1);
            _ = SpinWait.SpinUntil(() => Volatile.Read(ref _finished) >= expected, TimeSpan.FromSeconds(BlockedTimeoutSeconds));
        }

        /// <summary>Returns the fixture snapshot, gating later reads of the first two children.</summary>
        /// <param name="folder">The folder to read.</param>
        /// <param name="showHidden">Whether hidden entries are requested.</param>
        /// <param name="paths">The resulting paths.</param>
        /// <param name="hasLinks">Whether links were found.</param>
        /// <returns>Whether reading succeeded.</returns>
        public bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = showHidden;
            var flag = 0;
            if (string.Equals(folder, first, StringComparison.Ordinal))
            {
                flag = 1;
            }
            else if (string.Equals(folder, second, StringComparison.Ordinal))
            {
                flag = SecondFlag;
            }

            if (flag != 0 && Armed)
            {
                _ = Interlocked.Or(ref _started, flag);
                if (!SpinWait.SpinUntil(() => Released, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
                {
                    Volatile.Write(ref _timedOut, 1);
                }

                _ = Interlocked.Increment(ref _finished);
            }

            paths = [];
            if (string.Equals(folder, root, StringComparison.Ordinal))
            {
                paths = [first, second, child];
            }
            else if (flag == 1)
            {
                paths = [firstEntry];
            }
            else if (flag == SecondFlag)
            {
                paths = [secondEntry];
            }
            else if (string.Equals(folder, child, StringComparison.Ordinal))
            {
                paths = [grandchild];
            }

            hasLinks = false;
            return true;
        }

        /// <summary>Arms subsequent reads after the initial tree settles.</summary>
        internal void Arm() => Volatile.Write(ref _armed, 1);

        /// <summary>Releases the blocked reads.</summary>
        internal void Release() => Volatile.Write(ref _released, 1);
    }
}
