// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using AppKit;
using CoreGraphics;
using Foundation;
using Microsoft.Win32;

namespace RPF.Platform.MacOS;

/// <summary>A supplemental folder tree for a Cocoa folder panel.</summary>
internal sealed class MacFolderDialogRootTree : IDisposable
{
    /// <summary>The view width in points.</summary>
    private const int Width = 400;

    /// <summary>The view height in points.</summary>
    private const int Height = 160;

    /// <summary>The snapshot delivery interval.</summary>
    private const int PollMilliseconds = 200;

    /// <summary>The loaded-folder refresh interval.</summary>
    private const int RefreshMilliseconds = 2000;

    /// <summary>The owning chooser.</summary>
    private readonly NSOpenPanel _panel;

    /// <summary>The scroll container.</summary>
    private readonly NSScrollView _scroll;

    /// <summary>The native tree view.</summary>
    private readonly NSOutlineView _outline;

    /// <summary>The tree's single column.</summary>
    private readonly NSTableColumn _column;

    /// <summary>The root node.</summary>
    private readonly Node _root;

    /// <summary>All nodes, retained until the native view is detached.</summary>
    private readonly List<Node> _allNodes = [];

    /// <summary>The nodes currently in the tree.</summary>
    private readonly Dictionary<string, Node> _nodes = [with(comparer: StringComparer.Ordinal)];

    /// <summary>The bounded background snapshot scheduler.</summary>
    private readonly GtkFolderSnapshotScheduler _snapshots;

    /// <summary>The owner-thread delivery timer.</summary>
    private readonly DispatcherTimer _timer;

    /// <summary>The retained AppKit data source.</summary>
    private Source? _source;

    /// <summary>The first callback failure.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>The next periodic refresh time.</summary>
    private long _nextRefresh;

    /// <summary>Whether tree selection is being updated programmatically.</summary>
    private bool _synchronizing;

    /// <summary>Whether the native controls have been detached.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="MacFolderDialogRootTree"/> class.</summary>
    /// <param name="panel">The folder panel.</param>
    /// <param name="root">The existing root directory.</param>
    private MacFolderDialogRootTree(NSOpenPanel panel, string root)
    {
        _panel = panel;
        _root = NewNode(Path.GetFullPath(root));
        _snapshots = new(FolderDialogRootEntries.ReadCancellable, panel.ShowsHiddenFiles);
        _scroll = new(new CGRect(0, 0, Width, Height)) { HasVerticalScroller = true };
        _outline = new(new CGRect(0, 0, Width, Height)) { HeaderView = null };
        _column = new("folder") { Width = Width };
        _outline.AddColumn(_column);
        _outline.OutlineTableColumn = _column;
        _scroll.DocumentView = _outline;
        _timer = new() { Interval = TimeSpan.FromMilliseconds(PollMilliseconds) };
    }

    /// <summary>Gets the view composed into the native accessory.</summary>
    internal NSView View => _scroll;

    /// <inheritdoc />
    public void Dispose()
    {
        _disposed = true;
        _timer.Stop();
        _timer.Tick -= Tick;
        _snapshots.Dispose();
        _outline.SelectionDidChange -= SelectionChanged;
        _outline.DataSource = null;
        _scroll.DocumentView = null;
        _source?.Dispose();
        _outline.Dispose();
        _column.Dispose();
        _scroll.Dispose();
        foreach (var node in _allNodes)
        {
            if (!ReferenceEquals(node, _root))
            {
                node.Dispose();
            }
        }

        _root.Dispose();
    }

    /// <summary>Creates and starts a tree after construction is complete.</summary>
    /// <param name="panel">The owning chooser.</param>
    /// <param name="root">The existing root.</param>
    /// <returns>The initialized tree.</returns>
    internal static MacFolderDialogRootTree Create(NSOpenPanel panel, string root)
    {
        var tree = new MacFolderDialogRootTree(panel, root);
        try
        {
            tree.Start();
            return tree;
        }
        catch
        {
            tree.Dispose();
            throw;
        }
    }

    /// <summary>Rethrows an exception captured at a native callback boundary.</summary>
    internal void ThrowIfFailed() => _failure?.Throw();

    /// <summary>Synchronizes the selected row with the panel's current directory.</summary>
    internal void Synchronize() => Capture(SynchronizeCore);

    /// <summary>Checks whether a snapshot preserves the current node identities and order.</summary>
    /// <param name="current">The current children.</param>
    /// <param name="updated">The proposed children.</param>
    /// <returns>Whether the two sequences are identical.</returns>
    private static bool SameChildren(Node[] current, List<Node> updated)
    {
        if (current.Length != updated.Count)
        {
            return false;
        }

        for (var index = 0; index < current.Length; index++)
        {
            if (!ReferenceEquals(current[index], updated[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Attaches native callbacks after construction.</summary>
    private void Start()
    {
        _source = new(this);
        _outline.DataSource = _source;
        _outline.SelectionDidChange += SelectionChanged;
        _timer.Tick += Tick;
        _timer.Start();
        _outline.ReloadData();
        Synchronize();
    }

    /// <summary>Creates and retains a native node.</summary>
    /// <param name="path">The lexical path.</param>
    /// <returns>The retained node.</returns>
    private Node NewNode(string path)
    {
        var node = new Node(path);
        _allNodes.Add(node);
        _nodes.Add(path, node);
        return node;
    }

    /// <summary>Delivers results and schedules periodic refresh.</summary>
    /// <param name="sender">The timer.</param>
    /// <param name="e">The event data.</param>
    private void Tick(object? sender, EventArgs e) => Capture(() =>
    {
        FolderTreeVisibility.Refresh(_snapshots, _panel.ShowsHiddenFiles, LoadedFolders());
        while (_snapshots.TryDeliver(ApplySnapshot))
        {
            // Drain all completed work on the owner thread.
        }

        if (Environment.TickCount64 < _nextRefresh)
        {
            return;
        }

        _nextRefresh = Environment.TickCount64 + RefreshMilliseconds;
        foreach (var node in _nodes.Values)
        {
            if (node.Loaded)
            {
                _snapshots.Request(node.Path);
            }
        }
    });

    /// <summary>Enumerates folder paths whose children have been loaded.</summary>
    /// <returns>The loaded folder paths.</returns>
    private IEnumerable<string> LoadedFolders()
    {
        foreach (var node in _nodes.Values)
        {
            if (node.Loaded)
            {
                yield return node.Path;
            }
        }
    }

    /// <summary>Applies a current snapshot on the AppKit thread.</summary>
    /// <param name="result">The snapshot.</param>
    /// <param name="current">Whether it remains current.</param>
    private void ApplySnapshot(GtkFolderSnapshotScheduler.Result result, bool current)
    {
        if (!current || !_nodes.TryGetValue(result.Folder, out var parent))
        {
            return;
        }

        result.Error?.Throw();
        if (!result.Success)
        {
            return;
        }

        var children = new List<Node>(result.Paths.Length);
        foreach (var path in result.Paths)
        {
            if (!_nodes.TryGetValue(path, out var node))
            {
                node = NewNode(path);
            }

            children.Add(node);
        }

        if (SameChildren(parent.Children, children))
        {
            SynchronizeCore();
            return;
        }

        var retired = RetireRemoved(parent, children);
        parent.Children = [.. children];
        var previousSynchronization = _synchronizing;
        _synchronizing = true;
        try
        {
            _outline.ReloadItem(parent, true);
        }
        finally
        {
            _synchronizing = previousSynchronization;
        }

        foreach (var node in retired)
        {
            _ = _allNodes.Remove(node);
            node.Dispose();
        }

        SynchronizeCore();
    }

    /// <summary>Removes nodes absent from the new child snapshot.</summary>
    /// <param name="parent">The updated parent.</param>
    /// <param name="children">The new child list.</param>
    /// <returns>Nodes to dispose after the native reload.</returns>
    private List<Node> RetireRemoved(Node parent, List<Node> children)
    {
        var retired = new List<Node>();
        foreach (var old in parent.Children)
        {
            if (!children.Contains(old))
            {
                Forget(old, retired);
            }
        }

        return retired;
    }

    /// <summary>Retires a removed subtree and its pending work.</summary>
    /// <param name="node">The subtree root.</param>
    /// <param name="retired">Receives nodes to release after the native reload.</param>
    private void Forget(Node node, List<Node> retired)
    {
        foreach (var child in node.Children)
        {
            Forget(child, retired);
        }

        _snapshots.ForgetTree(node.Path);
        _ = _nodes.Remove(node.Path);
        retired.Add(node);
    }

    /// <summary>Updates the native selection from the chooser.</summary>
    private void SynchronizeCore()
    {
        var chain = FolderDialogRootPath.GetChain(_root.Path, _panel.DirectoryUrl?.Path);
        var previousSynchronization = _synchronizing;
        _synchronizing = true;
        try
        {
            var node = _root;
            for (var index = 1; index < chain.Length; index++)
            {
                Load(node);
                _outline.ExpandItem(node);
                if (!_nodes.TryGetValue(chain[index], out var child) || !node.Children.Contains(child))
                {
                    _outline.DeselectAll(null);
                    return;
                }

                node = child;
            }

            var row = chain.Length == 0 ? -1 : _outline.RowForItem(node);
            if (row < 0)
            {
                _outline.DeselectAll(null);
            }
            else
            {
                _outline.SelectRow(row, false);
            }
        }
        finally
        {
            _synchronizing = previousSynchronization;
        }
    }

    /// <summary>Navigates when a tree row is selected by the user.</summary>
    /// <param name="sender">The tree.</param>
    /// <param name="e">The event data.</param>
    private void SelectionChanged(object? sender, EventArgs e) => Capture(() =>
    {
        if (_synchronizing || _outline.SelectedRow < 0 || _outline.ItemAtRow(_outline.SelectedRow) is not Node node)
        {
            return;
        }

        _panel.DirectoryUrl = NSUrl.FromFilename(node.Path);
    });

    /// <summary>Schedules the first read of a node.</summary>
    /// <param name="node">The node to load.</param>
    private void Load(Node node)
    {
        if (node.Loaded)
        {
            return;
        }

        node.Loaded = true;
        _snapshots.Request(node.Path);
    }

    /// <summary>Prevents managed exceptions crossing a native callback boundary.</summary>
    /// <param name="action">The callback body.</param>
    private void Capture(Action action)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            action();
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>A retained AppKit identity for a lexical folder path.</summary>
    /// <param name="path">The folder path.</param>
    private sealed class Node(string path) : NSObject
    {
        /// <summary>Gets the lexical path.</summary>
        internal string Path { get; } = path;

        /// <summary>Gets the retained display label.</summary>
        internal NSString Name { get; } = new(System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(path)) is { Length: > 0 } name ? name : path);

        /// <summary>Gets or sets the current child snapshot.</summary>
        internal Node[] Children { get; set; } = [];

        /// <summary>Gets or sets whether snapshots have been requested.</summary>
        internal bool Loaded { get; set; }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Name.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>Supplies stable folder nodes to the outline view.</summary>
    /// <param name="owner">The owning tree.</param>
    private sealed class Source(MacFolderDialogRootTree owner) : NSOutlineViewDataSource
    {
        /// <inheritdoc />
        public override nint GetChildrenCount(NSOutlineView outlineView, NSObject? item)
        {
            if (item is null)
            {
                return 1;
            }

            var count = 0;
            owner.Capture(() =>
            {
                var node = (Node)item;
                owner.Load(node);
                count = node.Children.Length;
            });
            return count;
        }

        /// <inheritdoc />
        public override NSObject GetChild(NSOutlineView outlineView, nint childIndex, NSObject? item) =>
            item is Node node && childIndex >= 0 && childIndex < node.Children.Length ? node.Children[(int)childIndex] : owner._root;

        /// <inheritdoc />
        public override bool ItemExpandable(NSOutlineView outlineView, NSObject item) => item is Node;

        /// <inheritdoc />
        public override NSObject GetObjectValue(NSOutlineView outlineView, NSTableColumn? tableColumn, NSObject? item) =>
            item is Node node ? node.Name : owner._root.Name;
    }
}
