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
    /// <summary>Exercises expansion while unsupported-identity rebinding holds two reads.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool Loaded, bool Unsupported, bool Fallback, bool Blocked, bool Expanded, bool ChildLoaded, bool TimedOut) ExerciseRootTreeUnsupportedPriority(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "unsupported-priority-root")).FullName;
        var first = Directory.CreateDirectory(Path.Combine(root, "first")).FullName;
        var second = Directory.CreateDirectory(Path.Combine(root, "second")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(root, "third")).FullName;
        var firstEntry = Directory.CreateDirectory(Path.Combine(first, "entry")).FullName;
        var secondEntry = Directory.CreateDirectory(Path.Combine(second, "entry")).FullName;
        var grandchild = Directory.CreateDirectory(Path.Combine(child, "grandchild")).FullName;
        using var reader = new PrioritySnapshot(root, first, second, child, firstEntry, secondEntry, grandchild);
        var watcher = new UnsupportedPriorityWatch(Path.GetDirectoryName(root)!);
        using var probe = new UnsupportedPriorityProbe(root, (first, second, child), (firstEntry, secondEntry, grandchild), reader, watcher);
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        var result = Drive(() => dialog.ShowDialog(), probe.Step, PeriodicRefreshTimeoutTicks);
        return (result, probe.Loaded, probe.Unsupported, probe.Fallback, probe.Blocked, probe.Expanded, probe.ChildLoaded, reader.TimedOut);
    }

    /// <summary>Creates a tree whose identity reader reports unsupported for every path.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="snapshot">The controlled snapshot reader.</param>
    /// <param name="watcher">The controlled watcher factory.</param>
    /// <returns>The tree, view and owner-thread pump.</returns>
    private static (IDisposable Tree, nint View, MethodInfo Pump) CreateUnsupportedPriorityTree(nint window, string root, PrioritySnapshot snapshot, UnsupportedPriorityWatch watcher)
    {
        var framework = typeof(FileDialog).Assembly;
        var treeType = framework.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var snapshotType = framework.GetType("Microsoft.Win32.GtkFolderSnapshotReader", throwOnError: true)!;
        var identityReaderType = framework.GetType("Microsoft.Win32.GtkFolderIdentityReader", throwOnError: true)!;
        var identityType = framework.GetType("Microsoft.Win32.GtkFolderIdentity", throwOnError: true)!;
        var statusType = framework.GetType("Microsoft.Win32.GtkFolderIdentity+Status", throwOnError: true)!;
        var read = typeof(PrioritySnapshot).GetMethod(nameof(PrioritySnapshot.Read), BindingFlags.Instance | BindingFlags.Public)!;
        var snapshotReader = Delegate.CreateDelegate(snapshotType, snapshot, read);
        var identityMethod = typeof(FileDialogNativeTests).GetMethod(nameof(UnsupportedPriorityIdentity), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(identityType, statusType);
        var identityReader = Delegate.CreateDelegate(identityReaderType, identityMethod);
        Func<string, FileSystemWatcher> factory = watcher.Create;
        var chooser = FileChooser(window);
        var tree = (IDisposable)Activator.CreateInstance(treeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [chooser, root, false, snapshotReader, identityReader, factory], null)!;
        try
        {
            // Suppress the independent periodic content sweep so only identity fallback initiates the gated reads.
            treeType.GetField("_folderRescanAt", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(tree, long.MaxValue);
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

    /// <summary>Returns the unsupported status using the framework's private identity types.</summary>
    /// <typeparam name="TIdentity">The framework's identity type.</typeparam>
    /// <typeparam name="TStatus">The framework's identity status enum.</typeparam>
    /// <param name="folder">The requested folder.</param>
    /// <param name="identity">The unused identity.</param>
    /// <returns>The unsupported status.</returns>
    private static TStatus UnsupportedPriorityIdentity<TIdentity, TStatus>(string folder, out TIdentity identity)
        where TStatus : struct, Enum
    {
        _ = folder;
        identity = default!;
        return Enum.Parse<TStatus>("Unsupported");
    }

    /// <summary>Checks that expansion completes while both fallback reads are blocked.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreeUnsupportedPriority((bool? Result, bool Loaded, bool Unsupported, bool Fallback, bool Blocked, bool Expanded, bool ChildLoaded, bool TimedOut) observed)
    {
        await Assert.That(observed.Loaded).IsTrue();
        await Assert.That(observed.Unsupported).IsTrue();
        await Assert.That(observed.Fallback).IsTrue();
        await Assert.That(observed.Blocked).IsTrue();
        await Assert.That(observed.Expanded).IsTrue();
        await Assert.That(observed.ChildLoaded).IsTrue();
        await Assert.That(observed.TimedOut).IsFalse();
        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Drives an identity-unsupported tree while its maintenance reads are held.</summary>
    /// <param name="root">The tree root.</param>
    /// <param name="children">The three root children.</param>
    /// <param name="entries">The corresponding child entries.</param>
    /// <param name="reader">The controlled snapshot reader.</param>
    /// <param name="watcher">The controlled watcher factory.</param>
    private sealed class UnsupportedPriorityProbe(
        string root,
        (string First, string Second, string Third) children,
        (string First, string Second, string Third) entries,
        PrioritySnapshot reader,
        UnsupportedPriorityWatch watcher) : IDisposable
    {
        /// <summary>The injected tree.</summary>
        private IDisposable? _tree;

        /// <summary>The owner-thread pump.</summary>
        private MethodInfo? _pump;

        /// <summary>The GTK tree view.</summary>
        private nint _view;

        /// <summary>Whether the initial children were expanded.</summary>
        private bool _initialExpansion;

        /// <summary>Gets whether initial rows were loaded.</summary>
        internal bool Loaded { get; private set; }

        /// <summary>Gets whether identity sampling is unsupported.</summary>
        internal bool Unsupported { get; private set; }

        /// <summary>Gets whether the fallback was scheduled.</summary>
        internal bool Fallback { get; private set; }

        /// <summary>Gets whether both maintenance reads were blocked.</summary>
        internal bool Blocked { get; private set; }

        /// <summary>Gets whether the third child was expanded.</summary>
        internal bool Expanded { get; private set; }

        /// <summary>Gets whether the third child's entry appeared.</summary>
        internal bool ChildLoaded { get; private set; }

        /// <inheritdoc />
        public void Dispose()
        {
            reader.Release();
            _tree?.Dispose();
        }

        /// <summary>Processes one chooser automation tick.</summary>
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
                (_tree, _view, _pump) = CreateUnsupportedPriorityTree(window, root, reader, watcher);
            }

            var type = _tree.GetType();
            var identitySweep = type.GetField("_identitySweepAt", BindingFlags.Instance | BindingFlags.NonPublic)!;
            if (!reader.Armed)
            {
                identitySweep.SetValue(_tree, long.MaxValue);
            }

            _ = _pump!.Invoke(_tree, null);
            AdvanceInitial(type, identitySweep);
            AdvanceBlocked(window);
        }

        /// <summary>Loads initial rows and triggers one unsupported-identity sweep.</summary>
        /// <param name="type">The tree type.</param>
        /// <param name="identitySweep">The sweep deadline field.</param>
        private void AdvanceInitial(Type type, FieldInfo identitySweep)
        {
            if (!_initialExpansion && InitialRowsVisible())
            {
                ExpandPriorityRow(_view, "0:0");
                ExpandPriorityRow(_view, "0:1");
                _initialExpansion = true;
            }
            else if (!reader.Armed && _initialExpansion && InitialEntriesVisible() && UnsupportedAndUnwatched(type))
            {
                Loaded = true;
                Unsupported = true;
                reader.Arm();
                QueueForegroundRoot(type);
                watcher.AllowParent();
                identitySweep.SetValue(_tree, 0L);
            }
            else if (reader.Armed && !Fallback && (long)identitySweep.GetValue(_tree)! > 0)
            {
                Fallback = true;
            }
        }

        /// <summary>Checks the initial child rows.</summary>
        /// <returns>Whether all child rows are visible.</returns>
        private bool InitialRowsVisible() => TreeRowFolder(_view, "0:0") == children.First && TreeRowFolder(_view, "0:1") == children.Second && TreeRowFolder(_view, "0:2") == children.Third;

        /// <summary>Checks the initial child snapshots.</summary>
        /// <returns>Whether both entries are visible.</returns>
        private bool InitialEntriesVisible() => TreeRowFolder(_view, "0:0:0") == entries.First && TreeRowFolder(_view, "0:1:0") == entries.Second;

        /// <summary>Checks the unsupported identity and unavailable parent watch state.</summary>
        /// <param name="type">The tree type.</param>
        /// <returns>Whether both conditions hold.</returns>
        private bool UnsupportedAndUnwatched(Type type) =>
            (bool)type.GetField("_identityUnsupported", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)! &&
            !(bool)type.GetField("_parentWatched", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;

        /// <summary>Queues a foreground root refresh immediately before maintenance.</summary>
        /// <param name="type">The tree type.</param>
        private void QueueForegroundRoot(Type type)
        {
            var method = type.GetMethod("QueueDirty", BindingFlags.Instance | BindingFlags.NonPublic);
            if (method is not null)
            {
                _ = method.Invoke(_tree, [root, (byte)0]);
                return;
            }

            var dirty = (System.Collections.IDictionary)type.GetField("_dirty", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
            dirty[root] = (byte)0;
        }

        /// <summary>Expands the third child while the fallback reads remain held.</summary>
        /// <param name="window">The chooser.</param>
        private void AdvanceBlocked(nint window)
        {
            if (Fallback && reader.Started && !Expanded && ParentWatched())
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

        /// <summary>Checks whether the parent watch was recovered after fallback.</summary>
        /// <returns>Whether the parent watch is installed.</returns>
        private bool ParentWatched() => (bool)_tree!.GetType().GetField("_parentWatched", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_tree)!;
    }

    /// <summary>Temporarily fails parent-watch creation before permitting recovery.</summary>
    /// <param name="parent">The parent whose watch initially fails.</param>
    private sealed class UnsupportedPriorityWatch(string parent)
    {
        /// <summary>Whether parent-watch creation is enabled.</summary>
        private int _parentAllowed;

        /// <summary>Allows subsequent parent-watch creation.</summary>
        internal void AllowParent() => Volatile.Write(ref _parentAllowed, 1);

        /// <summary>Creates a watcher, optionally failing the parent.</summary>
        /// <param name="path">The watched directory.</param>
        /// <returns>A watcher for the directory.</returns>
        internal FileSystemWatcher Create(string path)
        {
            if (string.Equals(path, parent, StringComparison.Ordinal) && Volatile.Read(ref _parentAllowed) == 0)
            {
                throw new IOException("The test parent watch is temporarily unavailable.");
            }

            return new(path);
        }
    }
}
