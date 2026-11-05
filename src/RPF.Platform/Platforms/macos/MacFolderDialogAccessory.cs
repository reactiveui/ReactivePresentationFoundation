// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.ExceptionServices;
using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>Composes the folder-name entry and optional custom places into one panel accessory.</summary>
internal sealed partial class MacFolderDialogAccessory : IDisposable
{
    /// <summary>The width of the accessory.</summary>
    private const int Width = 400;

    /// <summary>The height of the name row.</summary>
    private const int RowHeight = 28;

    /// <summary>The height of the accessory when places are present.</summary>
    private const int FullHeight = 60;

    /// <summary>The height reserved for the root navigation tree.</summary>
    private const int TreeHeight = 164;

    /// <summary>The vertical offset of the places control.</summary>
    private const int PlacesOffset = 32;

    /// <summary>The label's vertical offset.</summary>
    private const int LabelOffset = 3;

    /// <summary>The label's width.</summary>
    private const int LabelWidth = 92;

    /// <summary>The label's height.</summary>
    private const int LabelHeight = 22;

    /// <summary>The entry's horizontal offset.</summary>
    private const int EntryOffset = 96;

    /// <summary>The entry's width.</summary>
    private const int EntryWidth = 304;

    /// <summary>The entry's height.</summary>
    private const int EntryHeight = 24;

    /// <summary>The panel owning the accessory.</summary>
    private readonly NSOpenPanel _panel;

    /// <summary>The container view.</summary>
    private readonly NSView _view;

    /// <summary>The entry label.</summary>
    private readonly NSTextField _label;

    /// <summary>The folder-name entry.</summary>
    private readonly NSTextField _entry;

    /// <summary>The optional custom places control.</summary>
    private readonly MacFolderDialogPlaces? _places;

    /// <summary>The captured anchored root, if specified.</summary>
    private readonly string? _root;

    /// <summary>Whether the tree includes hidden folders.</summary>
    private readonly bool _showHidden;

    /// <summary>The accessory height before adding a tree.</summary>
    private readonly int _baseHeight;

    /// <summary>The platform-independent selection state.</summary>
    private readonly FolderDialogNameState _state;

    /// <summary>The one-shot background root check.</summary>
    private FolderDialogRootProbe? _rootProbe;

    /// <summary>The optional rooted navigation tree.</summary>
    private MacFolderDialogRootTree? _rootTree;

    /// <summary>Whether the root check was started.</summary>
    private bool _probeStarted;

    /// <summary>A failure captured at a native callback boundary.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Whether the entry is being updated programmatically.</summary>
    private bool _updating;

    /// <summary>Initializes a new instance of the <see cref="MacFolderDialogAccessory"/> class without replacing the displayed initial directory.</summary>
    /// <param name="panel">The native panel.</param>
    /// <param name="hint">The initial name.</param>
    /// <param name="directory">The initial displayed directory, if specified.</param>
    /// <param name="places">The resolved custom places.</param>
    /// <param name="multiselect">Whether multiple folders can be selected.</param>
    /// <param name="root">The optional navigation root and captured startup values.</param>
    /// <param name="showHidden">Whether hidden folders are shown.</param>
    internal MacFolderDialogAccessory(
        NSOpenPanel panel,
        string hint,
        string? directory,
        string[] places,
        bool multiselect,
        (string? Root, FolderDialogPreflightSnapshot Snapshot) root,
        bool showHidden)
    {
        _panel = panel;
        _state = new(hint, panel.DirectoryUrl?.Path ?? directory, multiselect);
        _baseHeight = places.Length == 0 ? RowHeight : FullHeight;
        _showHidden = showHidden;
        _root = root.Snapshot.AnchorRoot(root.Root);
        _view = new(new CGRect(0, 0, Width, _baseHeight));

        _label = NSTextField.CreateLabel("Folder name:");
        _label.Frame = new(0, LabelOffset, LabelWidth, LabelHeight);
        _entry = new(new CGRect(EntryOffset, 1, EntryWidth, EntryHeight)) { StringValue = hint };
        _view.AddSubview(_label);
        _view.AddSubview(_entry);
        if (places.Length != 0)
        {
            _places = new(panel, places);
            _places.View.Frame = new(0, PlacesOffset, Width, RowHeight);
            _view.AddSubview(_places.View);
        }

        _entry.Changed += EntryChanged;
        _panel.SelectionDidChange += SelectionChanged;
        _panel.DidChangeToDirectory += DirectoryChanged;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _panel.SelectionDidChange -= SelectionChanged;
        _panel.DidChangeToDirectory -= DirectoryChanged;
        _entry.Changed -= EntryChanged;
        _panel.AccessoryView = null;
        _rootProbe?.Dispose();
        _rootTree?.Dispose();
        _places?.Dispose();
        _entry.Dispose();
        _label.Dispose();
        _view.Dispose();
    }

    /// <summary>Attaches the accessory before presenting or reopening the panel.</summary>
    internal void Attach()
    {
        _panel.AccessoryView = _view;
        NativeMethods.SetAccessoryViewDisclosed(_panel.Handle, ObjCRuntime.Selector.GetHandle("setAccessoryViewDisclosed:"), 1);
        if (!_probeStarted && _root is not null)
        {
            _probeStarted = true;
            _rootProbe = new(_root);
        }

        GC.KeepAlive(_panel);
    }

    /// <summary>Delivers a completed root check on the AppKit thread.</summary>
    internal void PumpRootProbe()
    {
        if (_rootProbe is null || !_rootProbe.TryTake(out var root))
        {
            return;
        }

        _rootProbe.Dispose();
        _rootProbe = null;
        if (root is null)
        {
            return;
        }

        _rootTree = MacFolderDialogRootTree.Create(_panel, root, _showHidden);
        _rootTree.View.Frame = new(0, _baseHeight, Width, TreeHeight);
        _view.AddSubview(_rootTree.View);
        _view.SetFrameSize(new(Width, _baseHeight + TreeHeight));
        _panel.AccessoryView = null;
        _panel.AccessoryView = _view;
        NativeMethods.SetAccessoryViewDisclosed(_panel.Handle, ObjCRuntime.Selector.GetHandle("setAccessoryViewDisclosed:"), 1);
    }

    /// <summary>Checks callback failures and resolves the tentative selection.</summary>
    /// <param name="names">The resolved folder paths.</param>
    /// <returns>Whether the selection identifies existing folders.</returns>
    internal bool TryResolve(out string[] names)
    {
        ThrowIfFailed();
        var previous = _state.Text;
        var resolved = _state.TryResolve(_panel.DirectoryUrl?.Path, MacFolderDialog.ReadSelection(_panel), out names);
        if (!string.Equals(previous, _state.Text, StringComparison.Ordinal))
        {
            UpdateText();
        }

        return resolved;
    }

    /// <summary>Rethrows a failure captured by a native event callback.</summary>
    internal void ThrowIfFailed()
    {
        _failure?.Throw();
        _places?.ThrowIfFailed();
        _rootTree?.ThrowIfFailed();
    }

    /// <summary>Records a user edit.</summary>
    /// <param name="sender">The entry.</param>
    /// <param name="e">The event data.</param>
    private void EntryChanged(object? sender, EventArgs e)
    {
        if (_updating)
        {
            return;
        }

        Capture(() => _state.EntryChanged(_entry.StringValue, _panel.DirectoryUrl?.Path));
    }

    /// <summary>Reflects the panel selection in the name entry.</summary>
    /// <param name="sender">The panel.</param>
    /// <param name="e">The event data.</param>
    private void SelectionChanged(object? sender, EventArgs e) => Capture(() =>
    {
        _state.SelectionChanged(_panel.DirectoryUrl?.Path, MacFolderDialog.ReadSelection(_panel));
        UpdateText();
    });

    /// <summary>Reflects navigation in the name entry.</summary>
    /// <param name="sender">The panel.</param>
    /// <param name="e">The new directory.</param>
    private void DirectoryChanged(object? sender, NSOpenSavePanelUrlEventArgs e) => Capture(() =>
    {
        _state.FolderChanged(e.NewDirectoryUrl?.Path);
        UpdateText();
        _rootTree?.Synchronize();
    });

    /// <summary>Updates the entry without treating the update as a user edit.</summary>
    private void UpdateText()
    {
        _updating = true;
        try
        {
            _entry.StringValue = _state.Text;
        }
        finally
        {
            _updating = false;
        }
    }

    /// <summary>Captures a callback failure for rethrow on the managed dialog loop.</summary>
    /// <param name="action">The callback work.</param>
    private void Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>AppKit's Objective-C message dispatch.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reveals the native accessory view.</summary>
        /// <param name="receiver">The panel handle.</param>
        /// <param name="selector">The property setter selector.</param>
        /// <param name="disclosed">Whether the accessory is visible.</param>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        internal static partial void SetAccessoryViewDisclosed(nint receiver, nint selector, byte disclosed);
    }
}
