// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>A supplemental, lazily populated local folder tree for a GTK chooser.</summary>
internal sealed partial class GtkFolderRootTree : IDisposable
{
    /// <summary>The requested tree width.</summary>
    private const int TreeWidth = 180;

    /// <summary>The requested tree height.</summary>
    private const int TreeHeight = 160;

    /// <summary>The number of tree model columns.</summary>
    private const int ColumnCount = 2;

    /// <summary>The borrowed file chooser.</summary>
    private readonly nint _chooser;

    /// <summary>The normalized lexical tree root.</summary>
    private readonly string _root;

    /// <summary>The root's parent, used to detect replacement of the root itself.</summary>
    private readonly string? _rootParent;

    /// <summary>The tree view widget.</summary>
    private readonly nint _tree;

    /// <summary>The tree model owned by the view.</summary>
    private readonly nint _model;

    /// <summary>The tree view selection.</summary>
    private readonly nint _selection;

    /// <summary>The managed thread that owns the GTK widgets.</summary>
    private readonly int _threadId;

    /// <summary>The rooted row expansion callback.</summary>
    private readonly RowExpandedHandler _expanded;

    /// <summary>The rooted selection callback.</summary>
    private readonly SelectionChangedHandler _changed;

    /// <summary>The chooser navigation callback.</summary>
    private readonly FolderChangedHandler _folderChanged;

    /// <summary>Folders whose rows have been expanded and need monitoring.</summary>
    private readonly HashSet<string> _loaded = [];

    /// <summary>Earliest retry times for temporarily unavailable foreground watches.</summary>
    private readonly Dictionary<string, long> _retryAt = [];

    /// <summary>Earliest retry times for temporarily unavailable foreground snapshots.</summary>
    private readonly Dictionary<string, long> _foregroundSnapshotRetryAt = [];

    /// <summary>Earliest retry times for temporarily unavailable periodic snapshots.</summary>
    private readonly Dictionary<string, long> _periodicSnapshotRetryAt = [];

    /// <summary>Earliest retry times for watches that failed during background preparation.</summary>
    private readonly Dictionary<string, long> _backgroundWatchRetryAt = [];

    /// <summary>Invalidated directories and their recursive and periodic flags.</summary>
    private readonly ConcurrentDictionary<string, byte> _dirty = [];

    /// <summary>Performs managed filesystem snapshots away from the GTK thread.</summary>
    private readonly GtkFolderSnapshotScheduler _snapshots;

    /// <summary>Prepares watchers and identities away from the GTK thread.</summary>
    private readonly GtkFolderWatchScheduler _watches;

    /// <summary>Creates watchers, optionally using injected native-test operations.</summary>
    private readonly Func<string, FileSystemWatcher>? _watcherFactory;

    /// <summary>Watcher removals deferred until the snapshot gate has been released.</summary>
    private readonly List<string> _deferredUnwatch = [];

    /// <summary>Requests and their periodic flags deferred while the snapshot gate is held.</summary>
    private readonly Dictionary<string, bool> _deferredSnapshotRequests = [];

    /// <summary>Whether snapshot reconciliation is active.</summary>
    private bool _applyingSnapshot;

    /// <summary>Whether chooser selection needs synchronization after reconciliation.</summary>
    private bool _snapshotNeedsSelection;

    /// <summary>The filesystem invalidation monitor, if initialized.</summary>
    private GtkFolderRootMonitor? _monitor;

    /// <summary>Whether all loaded directories need rescanning after a monitor error.</summary>
    private int _dirtyAll;

    /// <summary>Whether the root's parent watch needs to be checked after an error.</summary>
    private int _parentWatchInvalid;

    /// <summary>Whether the root's parent watch was last installed successfully.</summary>
    private bool _parentWatched;

    /// <summary>Earliest time to check or retry the root's parent watch.</summary>
    private long _parentWatchAt;

    /// <summary>Whether teardown has begun.</summary>
    private int _closed;

    /// <summary>The row expansion signal identifier.</summary>
    private nuint _expandedSignal;

    /// <summary>The selection change signal identifier.</summary>
    private nuint _changedSignal;

    /// <summary>The chooser navigation signal identifier.</summary>
    private nuint _folderChangedSignal;

    /// <summary>Whether the tree selection is being synchronized from the chooser.</summary>
    private bool _synchronizing;

    /// <summary>The owned scrolled window.</summary>
    private nint _widget;

    /// <summary>The first exception captured by a callback.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderRootTree"/> class without changing the chooser's initial folder.</summary>
    /// <param name="chooser">The borrowed GTK file chooser.</param>
    /// <param name="root">The root folder shown in the tree.</param>
    /// <param name="showHidden">Whether hidden directories are included.</param>
    /// <param name="snapshotReader">An optional managed snapshot reader.</param>
    internal GtkFolderRootTree(nint chooser, string root, bool showHidden, GtkFolderSnapshotReader? snapshotReader = null)
        : this(chooser, root, showHidden, snapshotReader, null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFolderRootTree"/> class with managed filesystem operations.</summary>
    /// <param name="chooser">The borrowed GTK chooser.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="showHidden">Whether hidden entries are visible.</param>
    /// <param name="snapshotReader">An optional snapshot operation.</param>
    /// <param name="identityReader">An optional identity operation.</param>
    /// <param name="watcherFactory">An optional watcher factory.</param>
    internal GtkFolderRootTree(
        nint chooser,
        string root,
        bool showHidden,
        GtkFolderSnapshotReader? snapshotReader,
        GtkFolderIdentityReader? identityReader,
        Func<string, FileSystemWatcher>? watcherFactory)
    {
        _chooser = chooser;
        _snapshots = snapshotReader is null
            ? new(GtkFolderRootEntries.TryGetChildrenWithLinksCancellable, showHidden)
            : new(snapshotReader, showHidden);
        _watches = new(identityReader);
        _watcherFactory = watcherFactory;
        _threadId = Environment.CurrentManagedThreadId;
        _expanded = OnRowExpanded;
        _changed = OnSelectionChanged;
        _folderChanged = OnFolderChanged;
        GtkFileSystemPath.Validate(root);
        (_root, _rootParent) = GetRootPaths(root);
        nint model = 0;
        try
        {
            _widget = UnsafeNativeMethods.ScrolledWindowNew(0, 0);
            if (_widget == 0)
            {
                throw new InvalidOperationException("GTK could not create the folder tree container.");
            }

            _ = UnsafeNativeMethods.RefSink(_widget);
            NativeMethods.SetWidgetName(_widget, "rpf-folder-root-container");
            UnsafeNativeMethods.SetSizeRequest(_widget, TreeWidth, TreeHeight);
            model = CreateModel();
            if (model == 0)
            {
                throw new InvalidOperationException("GTK could not create the folder tree model.");
            }

            _model = model;
            _tree = CreateTreeView(model);
            _selection = UnsafeNativeMethods.TreeViewGetSelection(_tree);
            unsafe
            {
                AddFolder(_root, null);
            }

            ConnectSignals();
            SynchronizeCurrentFolder();
        }
        catch
        {
            Disconnect();
            throw;
        }
        finally
        {
            if (model != 0)
            {
                UnsafeNativeMethods.Unref(model);
            }
        }
    }

    /// <summary>Handles a row expansion.</summary>
    /// <param name="tree">The tree view.</param>
    /// <param name="iter">The row iterator.</param>
    /// <param name="path">The row path.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void RowExpandedHandler(nint tree, nint iter, nint path, nint data);

    /// <summary>Handles a selection change.</summary>
    /// <param name="selection">The tree selection.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void SelectionChangedHandler(nint selection, nint data);

    /// <summary>Handles a chooser folder change.</summary>
    /// <param name="chooser">The file chooser.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void FolderChangedHandler(nint chooser, nint data);

    /// <summary>Gets or sets the callback invoked before tree navigation starts.</summary>
    internal Action<string>? NavigationRequested { get; set; }

    /// <summary>Gets the owned scrolled window to add to the dialog's layout.</summary>
    internal nint Widget => _widget;

    /// <inheritdoc />
    public void Dispose() => Disconnect();

    /// <summary>Restores tree selection to the chooser's actual folder after a failed request.</summary>
    internal void RestoreCurrentFolderSelection() => SynchronizeCurrentFolder();

    /// <summary>Disconnects callbacks and destroys the widget on its creating GTK thread.</summary>
    internal void Disconnect()
    {
        if (Environment.CurrentManagedThreadId != _threadId)
        {
            throw new InvalidOperationException("The GTK folder tree must be disconnected on its creating thread.");
        }

        _ = Interlocked.Exchange(ref _closed, 1);
        _snapshots.Dispose();
        _watches.Dispose();
        _monitor?.Dispose();
        _cleanupErrors.Close();

        if (_folderChangedSignal != 0)
        {
            NativeMethods.Disconnect(_chooser, _folderChangedSignal);
            _folderChangedSignal = 0;
        }

        if (_expandedSignal != 0)
        {
            NativeMethods.Disconnect(_tree, _expandedSignal);
            _expandedSignal = 0;
        }

        if (_changedSignal != 0)
        {
            NativeMethods.Disconnect(_selection, _changedSignal);
            _changedSignal = 0;
        }

        if (_widget != 0)
        {
            NativeMethods.Destroy(_widget);
            UnsafeNativeMethods.Unref(_widget);
            _widget = 0;
        }

        GC.KeepAlive(_expanded);
        GC.KeepAlive(_changed);
        GC.KeepAlive(_folderChanged);
    }

    /// <summary>Rethrows any exception captured at a native callback boundary.</summary>
    internal void ThrowIfFailed()
    {
        _failure?.Throw();
        _cleanupErrors.ThrowIfFailed();
        _watches.ThrowIfFailed();
        SynchronizeHiddenVisibility();
        DrainInvalidations();
        _failure?.Throw();
        _cleanupErrors.ThrowIfFailed();
        _watches.ThrowIfFailed();
    }

    /// <summary>Creates the native tree model with its fixed string columns.</summary>
    /// <returns>The owned model reference.</returns>
    private static unsafe nint CreateModel()
    {
        var stringType = UnsafeNativeMethods.TypeFromName("gchararray");
        nint* types = stackalloc nint[ColumnCount] { stringType, stringType };
        return UnsafeNativeMethods.TreeStoreNew(ColumnCount, types);
    }

    /// <summary>Normalizes the root and finds its lexical parent.</summary>
    /// <param name="root">The requested root.</param>
    /// <returns>The normalized root and its parent, if any.</returns>
    private static (string Root, string? Parent) GetRootPaths(string root)
    {
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        return (path, Path.GetDirectoryName(path));
    }

    /// <summary>Tracks the chooser's effective visibility, including user changes.</summary>
    private void SynchronizeHiddenVisibility()
    {
        if (!_snapshots.SetShowHidden(NativeMethods.GetShowHidden(_chooser) != 0))
        {
            return;
        }

        foreach (var folder in _loaded)
        {
            ProcessFolder(folder);
        }
    }

    /// <summary>Connects tree and chooser notifications for the widget lifetime.</summary>
    private void ConnectSignals()
    {
        _monitor = _watcherFactory is null ? new(InvalidateFolder, _cleanupErrors.Queue) : new(InvalidateFolder, _watcherFactory, _cleanupErrors.Queue);
        _expandedSignal = NativeMethods.Connect(_tree, "row-expanded", Marshal.GetFunctionPointerForDelegate(_expanded), 0, 0, 0);
        _changedSignal = NativeMethods.Connect(_selection, "changed", Marshal.GetFunctionPointerForDelegate(_changed), 0, 0, 0);
        _folderChangedSignal = NativeMethods.Connect(_chooser, "current-folder-changed", Marshal.GetFunctionPointerForDelegate(_folderChanged), 0, 0, 0);
    }

    /// <summary>Creates and configures the native tree view.</summary>
    /// <param name="model">The borrowed tree model.</param>
    /// <returns>The created view widget.</returns>
    private nint CreateTreeView(nint model)
    {
        var tree = UnsafeNativeMethods.TreeViewNew(model);
        if (tree == 0)
        {
            throw new InvalidOperationException("GTK could not create the folder tree view.");
        }

        UnsafeNativeMethods.ContainerAdd(_widget, tree);
        NativeMethods.SetWidgetName(tree, "rpf-folder-root-tree");
        var accessible = NativeMethods.GetWidgetAccessible(tree);
        if (accessible != 0)
        {
            NativeMethods.SetAccessibleName(accessible, CommonDialogResources.GetString("FolderNavigationAccessibleName"));
        }

        UnsafeNativeMethods.SetHeadersVisible(tree, 0);
        var renderer = UnsafeNativeMethods.CellRendererTextNew();
        var column = UnsafeNativeMethods.TreeViewColumnNew();
        UnsafeNativeMethods.ColumnPackStart(column, renderer, 1);
        UnsafeNativeMethods.ColumnAddAttribute(column, renderer, "text", 0);
        _ = UnsafeNativeMethods.TreeViewAppendColumn(tree, column);
        return tree;
    }

    /// <summary>Adds a folder and its expansion placeholder.</summary>
    /// <param name="folder">The folder path.</param>
    /// <param name="parent">The parent iterator, or null for a root row.</param>
    /// <param name="before">The next sibling, or null to append.</param>
    private unsafe void AddFolder(string folder, UnsafeNativeMethods.TreeIter* parent, UnsafeNativeMethods.TreeIter* before = null)
    {
        GtkFileSystemPath.Validate(folder);
        UnsafeNativeMethods.TreeStoreInsertBefore(_model, out var iter, parent, before);
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        SetString(ref iter, 0, name.Length == 0 ? folder : name);
        SetString(ref iter, 1, folder);
        UnsafeNativeMethods.TreeStoreAppend(_model, out var placeholder, &iter);
        SetString(ref placeholder, 0, string.Empty);
        SetString(ref placeholder, 1, string.Empty);
    }

    /// <summary>Sets a string value in the tree model.</summary>
    /// <param name="iter">The row iterator.</param>
    /// <param name="column">The model column.</param>
    /// <param name="value">The string value.</param>
    private void SetString(ref UnsafeNativeMethods.TreeIter iter, int column, string value)
    {
        UnsafeNativeMethods.Value nativeValue = default;
        try
        {
            _ = UnsafeNativeMethods.ValueInit(ref nativeValue, UnsafeNativeMethods.TypeFromName("gchararray"));
            UnsafeNativeMethods.ValueSetString(ref nativeValue, value);
            UnsafeNativeMethods.TreeStoreSetValue(_model, ref iter, column, ref nativeValue);
        }
        finally
        {
            UnsafeNativeMethods.ValueUnset(ref nativeValue);
        }
    }

    /// <summary>Gets the folder path from a row.</summary>
    /// <param name="iter">The row iterator.</param>
    /// <returns>The folder path.</returns>
    private string GetFolder(ref UnsafeNativeMethods.TreeIter iter)
    {
        UnsafeNativeMethods.Value value = default;
        try
        {
            UnsafeNativeMethods.TreeModelGetValue(_model, ref iter, 1, ref value);
            var pointer = UnsafeNativeMethods.ValueGetString(ref value);
            return pointer == 0 ? string.Empty : GtkFileSystemPath.Decode(pointer);
        }
        finally
        {
            UnsafeNativeMethods.ValueUnset(ref value);
        }
    }

    /// <summary>Populates a row when it is expanded.</summary>
    /// <param name="tree">The tree view.</param>
    /// <param name="iterPointer">The row iterator pointer.</param>
    /// <param name="path">The row path.</param>
    /// <param name="data">The callback data.</param>
    private unsafe void OnRowExpanded(nint tree, nint iterPointer, nint path, nint data)
    {
        try
        {
            var iter = *(UnsafeNativeMethods.TreeIter*)iterPointer;
            var folder = GetFolder(ref iter);
            if (folder.Length == 0)
            {
                return;
            }

            _ = _loaded.Add(folder);
            if (_applyingSnapshot)
            {
                _deferredSnapshotRequests[folder] = false;
            }
            else
            {
                ProcessFolder(folder);
            }
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Updates the chooser for a selected folder.</summary>
    /// <param name="selection">The tree selection.</param>
    /// <param name="data">The callback data.</param>
    private void OnSelectionChanged(nint selection, nint data)
    {
        if (_synchronizing)
        {
            return;
        }

        try
        {
            if (UnsafeNativeMethods.TreeSelectionGetSelected(selection, out _, out var iter) != 0)
            {
                var folder = GetFolder(ref iter);
                if (folder.Length != 0)
                {
                    NavigationRequested?.Invoke(folder);
                    _ = NativeMethods.CurrentFolder(_chooser, folder);
                }
            }
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Reflects native chooser navigation without feeding selection back into it.</summary>
    /// <param name="chooser">The emitting chooser.</param>
    /// <param name="data">The callback data.</param>
    private void OnFolderChanged(nint chooser, nint data)
    {
        try
        {
            SynchronizeCurrentFolder();
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Updates the selection from the chooser's current local folder.</summary>
    private void SynchronizeCurrentFolder()
    {
        var native = NativeMethods.GetCurrentFolder(_chooser);
        string? folder = null;
        if (native != 0)
        {
            try
            {
                folder = GtkFileSystemPath.Decode(native);
            }
            finally
            {
                NativeMethods.Free(native);
            }
        }

        var previous = _synchronizing;
        _synchronizing = true;
        try
        {
            if (!TrySelectFolder(folder))
            {
                UnsafeNativeMethods.TreeSelectionUnselectAll(_selection);
            }
        }
        finally
        {
            _synchronizing = previous;
        }
    }

    /// <summary>Selects an existing row under the lexical root, expanding its ancestors.</summary>
    /// <param name="folder">The chooser's current folder.</param>
    /// <returns>Whether the matching row was selected.</returns>
    private bool TrySelectFolder(string? folder)
    {
        if (string.IsNullOrEmpty(folder) || !Path.IsPathFullyQualified(folder))
        {
            return false;
        }

        var relative = Path.GetRelativePath(_root, folder);
        if (relative == ".." || relative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(relative) ||
            UnsafeNativeMethods.TreeModelIterFirst(_model, out var current) == 0)
        {
            return false;
        }

        var path = _root;
        if (relative != ".")
        {
            foreach (var segment in relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
            {
                path = Path.Combine(path, segment);
                if (!ExpandAndFindChild(ref current, path, out var child))
                {
                    return false;
                }

                current = child;
            }
        }

        UnsafeNativeMethods.TreeSelectionSelectIter(_selection, ref current);
        return true;
    }

    /// <summary>Expands a parent row and finds an immediate child by its full path.</summary>
    /// <param name="parent">The parent iterator.</param>
    /// <param name="path">The child's path.</param>
    /// <param name="child">The matching iterator, when found.</param>
    /// <returns>Whether the child exists in the tree.</returns>
    private bool ExpandAndFindChild(ref UnsafeNativeMethods.TreeIter parent, string path, out UnsafeNativeMethods.TreeIter child)
    {
        var treePath = UnsafeNativeMethods.TreeModelGetPath(_model, ref parent);
        if (treePath == 0)
        {
            child = default;
            return false;
        }

        try
        {
            _ = UnsafeNativeMethods.TreeViewExpandRow(_tree, treePath, 0);
        }
        finally
        {
            UnsafeNativeMethods.TreePathFree(treePath);
        }

        return FindChild(ref parent, path, out child);
    }

    /// <summary>Finds an existing child without changing expansion state.</summary>
    /// <param name="parent">The parent iterator.</param>
    /// <param name="path">The child's lexical path.</param>
    /// <param name="child">The matching iterator, when found.</param>
    /// <returns>Whether a matching child exists.</returns>
    private bool FindChild(ref UnsafeNativeMethods.TreeIter parent, string path, out UnsafeNativeMethods.TreeIter child)
    {
        if (UnsafeNativeMethods.TreeModelIterChildren(_model, out child, ref parent) == 0)
        {
            return false;
        }

        do
        {
            if (string.Equals(GetFolder(ref child), path, StringComparison.Ordinal))
            {
                return true;
            }
        }
        while (UnsafeNativeMethods.TreeModelIterNext(_model, ref child) != 0);

        return false;
    }
}
