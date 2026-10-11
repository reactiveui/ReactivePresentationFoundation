// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Maintains a folder-name hint independently of the chooser's current directory.</summary>
internal sealed class GtkFolderNameEntry
{
    /// <summary>Spacing between the label and the entry.</summary>
    private const int EntrySpacing = 6;

    /// <summary>The entry owned by the chooser.</summary>
    private readonly nint _entry;

    /// <summary>The stable extra-widget container, retained when a root tree arrives.</summary>
    private readonly nint _content;

    /// <summary>The chooser that owns the entry.</summary>
    private readonly nint _chooser;

    /// <summary>The dialog receiving an explicit entry activation.</summary>
    private readonly nint _dialog;

    /// <summary>Whether the chooser accepts multiple folders.</summary>
    private readonly bool _multiselect;

    /// <summary>The safe startup preview already installed in the entry.</summary>
    private readonly string _initialName;

    /// <summary>Keeps the selection callback alive.</summary>
    private readonly SignalHandler _selectionChanged;

    /// <summary>Keeps the entry callback alive.</summary>
    private readonly SignalHandler _entryChanged;

    /// <summary>Keeps the entry activation callback alive.</summary>
    private readonly SignalHandler _entryActivated;

    /// <summary>Keeps the folder navigation callback alive.</summary>
    private readonly SignalHandler _folderChanged;

    /// <summary>The selection callback connection.</summary>
    private readonly nuint _selectionSignal;

    /// <summary>The entry callback connection.</summary>
    private readonly nuint _entrySignal;

    /// <summary>The entry activation callback connection.</summary>
    private readonly nuint _activationSignal;

    /// <summary>The folder navigation callback connection.</summary>
    private readonly nuint _folderSignal;

    /// <summary>A failure caught at the unmanaged callback boundary.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Whether a folder change replaced the startup preview before it was applied.</summary>
    private bool _initialPreviewReplaced;

    /// <summary>Whether the final startup-name step has been reached.</summary>
    private bool _initialNameApplied;

    /// <summary>Whether an entry change is programmatic.</summary>
    private string? _updatingText;

    /// <summary>Whether the entry overrides the native selection.</summary>
    private bool _useEntry;

    /// <summary>The last child reflected in the name entry.</summary>
    private List<string>? _lastSelected;

    /// <summary>Whether the latest observed native selection contains child paths.</summary>
    private bool _nativeSelectionPresent;

    /// <summary>The last local selection from the folder just left.</summary>
    private List<string>? _previousFolderSelection;

    /// <summary>The last folder reported by GTK.</summary>
    private string? _currentFolder;

    /// <summary>The owned GFile identifying the outstanding initial folder request.</summary>
    private nint _initialFolderFile;

    /// <summary>Whether a native selection change is caused by editing the entry.</summary>
    private bool _clearingSelection;

    /// <summary>Whether the active native clear has reported an empty selection.</summary>
    private bool _clearReportedEmpty;

    /// <summary>Counts native selection notifications, including those during a clear.</summary>
    private long _selectionRevision;

    /// <summary>Counts entry edits that are not programmatic updates.</summary>
    private long _entryEditRevision;

    /// <summary>The folder most recently requested through the supplemental tree.</summary>
    private string? _treeNavigationTarget;

    /// <summary>The manual-edit revision when that tree request started.</summary>
    private long _treeNavigationEditRevision;

    /// <summary>Identifies each tree request or committed superseding folder.</summary>
    private long _treeNavigationGeneration;

    /// <summary>Whether GTK has committed the current tree request.</summary>
    private bool _treeNavigationCommitted;

    /// <summary>Whether the tree request's preceding native selection has remained unchanged.</summary>
    private bool _treeSourceSelectionUnchanged;

    /// <summary>Counts stable, nonempty native selections.</summary>
    private long _meaningfulSelectionRevision;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderNameEntry"/> class.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <param name="dialog">The dialog that owns the chooser.</param>
    /// <param name="name">The initial folder-name hint.</param>
    /// <param name="multiselect">Whether the chooser accepts multiple folders.</param>
    /// <param name="rootTree">The optional navigation tree widget.</param>
    internal GtkFolderNameEntry(nint chooser, nint dialog, string name, bool multiselect, nint rootTree = 0)
    {
        _chooser = chooser;
        _dialog = dialog;
        _multiselect = multiselect;
        _initialName = name;
        var box = NativeMethods.CreateBox(0, EntrySpacing);
        var label = NativeMethods.CreateMnemonicLabel(CommonDialogResources.GetString("GtkFolderNameLabel"));
        _entry = NativeMethods.CreateEntry();
        NativeMethods.SetWidgetName(_entry, "rpf-folder-name");
        NativeMethods.SetMnemonicWidget(label, _entry);
        var accessible = NativeMethods.GetWidgetAccessible(_entry);
        var labelText = Marshal.PtrToStringUTF8(NativeMethods.GetLabelText(label));
        if (accessible != 0 && labelText is not null)
        {
            NativeMethods.SetAccessibleName(accessible, labelText);
        }

        NativeMethods.PackBox(box, label, 0, 0, 0);
        NativeMethods.PackBox(box, _entry, 1, 1, 0);
        _content = NativeMethods.CreateBox(1, EntrySpacing);
        if (rootTree != 0)
        {
            NativeMethods.PackBox(_content, rootTree, 1, 1, 0);
        }

        NativeMethods.PackBox(_content, box, 0, 0, 0);
        NativeMethods.SetExtraWidget(chooser, _content);
        NativeMethods.SetEntryText(_entry, name);
        _useEntry = name.Length != 0;
        _selectionChanged = OnSelectionChanged;
        _entryChanged = OnEntryChanged;
        _entryActivated = OnEntryActivated;
        _folderChanged = OnFolderChanged;
        _selectionSignal = NativeMethods.Connect(chooser, "selection-changed", Marshal.GetFunctionPointerForDelegate(_selectionChanged), 0, 0, 0);
        _entrySignal = NativeMethods.Connect(_entry, "changed", Marshal.GetFunctionPointerForDelegate(_entryChanged), 0, 0, 0);
        _activationSignal = NativeMethods.Connect(_entry, "activate", Marshal.GetFunctionPointerForDelegate(_entryActivated), 0, 0, 0);
        _folderSignal = NativeMethods.Connect(chooser, "current-folder-changed", Marshal.GetFunctionPointerForDelegate(_folderChanged), 0, 0, 0);
    }

    /// <summary>A native GTK signal callback.</summary>
    /// <param name="instance">The emitting widget.</param>
    /// <param name="data">The native callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void SignalHandler(nint instance, nint data);

    /// <summary>Gets the generation changed by edits, native selection and navigation.</summary>
    internal long Revision { get; private set; }

    /// <summary>Gets the generation of the latest tree navigation request.</summary>
    internal long TreeNavigationGeneration => _treeNavigationGeneration;

    /// <summary>Gets or sets the callback that restores the tree after a failed request.</summary>
    internal Action? TreeNavigationRetired { get; set; }

    /// <summary>Captures the user intent behind an overriding typed name.</summary>
    /// <returns>The edit, meaningful-selection and tree generations, or null when native selection owns the entry.</returns>
    internal (long Edit, long Selection, long Tree)? CaptureEntryIntent() =>
        _useEntry ? (_entryEditRevision, _meaningfulSelectionRevision, _treeNavigationGeneration) : null;

    /// <summary>Requests the initial folder and retains its native request identity.</summary>
    /// <param name="folder">The resolved initial folder.</param>
    internal void RequestInitialFolder(string folder)
    {
        _initialFolderFile = NativeMethods.CreateFolderFile(folder);
        if (NativeMethods.SetCurrentFolderFile(_chooser, _initialFolderFile, 0) != 0)
        {
            return;
        }

        ReleaseInitialFolderFile();
    }

    /// <summary>Requests GTK navigation to a validated folder.</summary>
    /// <param name="folder">The validated destination.</param>
    /// <returns>Whether GTK started the request.</returns>
    internal bool RequestFolderNavigation(string folder)
    {
        var file = NativeMethods.CreateFolderFile(folder);
        if (file == 0)
        {
            return false;
        }

        try
        {
            return NativeMethods.SetCurrentFolderFile(_chooser, file, 0) != 0;
        }
        finally
        {
            UnsafeNativeMethods.Unref(file);
        }
    }

    /// <summary>Applies a changed startup hint without overwriting a reentrant edit.</summary>
    /// <param name="name">The validated startup hint.</param>
    internal void ApplyInitialName(string name)
    {
        _initialNameApplied = true;
        if (_entryEditRevision != 0 ||
            (string.Equals(name, _initialName, StringComparison.Ordinal) && (name.Length == 0 || !_initialPreviewReplaced || _meaningfulSelectionRevision != 0)))
        {
            return;
        }

        _useEntry = name.Length != 0;
        SetEntryText(name);
    }

    /// <summary>Records a tree navigation before GTK begins its asynchronous request.</summary>
    /// <param name="folder">The folder selected in the tree.</param>
    internal void BeginTreeNavigation(string folder)
    {
        Revision++;
        _treeNavigationGeneration++;
        _treeNavigationTarget = folder;
        _treeNavigationEditRevision = _entryEditRevision;
        var current = CurrentFolder(_chooser);
        _treeNavigationCommitted = FolderDialogNameSyntax.SameUnixFolder(current, folder);
        RememberPendingTreeSelection(current);
        _treeSourceSelectionUnchanged = _nativeSelectionPresent && !_treeNavigationCommitted && current is not null &&
            FolderDialogNameSyntax.SameUnixFolder(current, _currentFolder) &&
            _lastSelected is { Count: > 0 } selected && IsChildSelection(current, selected);
    }

    /// <summary>Captures a still-pending tree request and its user-input revisions.</summary>
    /// <returns>The request, or null after it has committed.</returns>
    internal (string Target, long Generation, long Edit, long Selection)? PendingTreeNavigation() =>
        _treeNavigationTarget is { } target && !_treeNavigationCommitted
            ? (target, _treeNavigationGeneration, _entryEditRevision, _meaningfulSelectionRevision)
            : null;

    /// <summary>Captures the confirmed tree request and its user-input revisions.</summary>
    /// <returns>The confirmed request, or null.</returns>
    internal (long Generation, long Edit, long Selection)? CommittedTreeNavigation() =>
        _treeNavigationTarget is not null && _treeNavigationCommitted
            ? (_treeNavigationGeneration, _entryEditRevision, _meaningfulSelectionRevision)
            : null;

    /// <summary>Checks whether a captured tree request still belongs to the same user input.</summary>
    /// <param name="generation">The captured request generation.</param>
    /// <param name="edit">The captured manual-edit revision.</param>
    /// <param name="selection">The captured native-selection revision.</param>
    /// <returns>Whether the request remains current.</returns>
    internal bool TreeNavigationIsCurrent(long generation, long edit, long selection) =>
        _treeNavigationTarget is not null && _treeNavigationGeneration == generation &&
        _entryEditRevision == edit && _meaningfulSelectionRevision == selection;

    /// <summary>Checks whether the current tree request has committed in GTK.</summary>
    /// <returns>Whether its folder-change notification was observed.</returns>
    internal bool TreeNavigationCommitted() => _treeNavigationCommitted;

    /// <summary>Checks whether a native selection repeats the folder just left by a tree request.</summary>
    /// <param name="selected">The native selection.</param>
    /// <param name="folder">The current chooser folder.</param>
    /// <returns>Whether the selection is a known stale tree-navigation snapshot.</returns>
    internal bool IsStaleTreeSelection(List<string> selected, string? folder) =>
        _treeNavigationCommitted && IsPreviousFolderSelection(selected, folder);

    /// <summary>Retires a failed or expired tree request if it is still current.</summary>
    /// <param name="generation">The request generation.</param>
    internal void CancelTreeNavigation(long generation)
    {
        if (_treeNavigationGeneration != generation)
        {
            return;
        }

        _treeNavigationTarget = null;
        _treeNavigationGeneration++;
        _treeNavigationCommitted = false;
        _treeSourceSelectionUnchanged = false;
        TreeNavigationRetired?.Invoke();
    }

    /// <summary>Finds the file chooser widget that owns the extra widget.</summary>
    /// <returns>The borrowed chooser widget, or zero if it is unavailable.</returns>
    internal nint FindChooserWidget()
    {
        var type = NativeMethods.GetFileChooserWidgetType();
        for (var widget = _content; widget != 0; widget = NativeMethods.GetStartupParent(widget))
        {
            if (NativeMethods.IsInstanceOf(widget, type) != 0)
            {
                return widget;
            }
        }

        return 0;
    }

    /// <summary>Captures raw native navigation and entry state before deferred acceptance.</summary>
    /// <returns>The immutable current folder and entry text.</returns>
    internal (string? Folder, string? Text) CaptureState() =>
        (CurrentFolder(_chooser), Marshal.PtrToStringUTF8(NativeMethods.GetEntryText(_entry)));

    /// <summary>Disconnects callbacks before the chooser is destroyed.</summary>
    /// <param name="chooser">The native chooser.</param>
    internal void Disconnect(nint chooser)
    {
        NativeMethods.Disconnect(chooser, _selectionSignal);
        NativeMethods.Disconnect(_entry, _entrySignal);
        NativeMethods.Disconnect(_entry, _activationSignal);
        NativeMethods.Disconnect(chooser, _folderSignal);
        ReleaseInitialFolderFile();
        GC.KeepAlive(_selectionChanged);
        GC.KeepAlive(_entryChanged);
        GC.KeepAlive(_entryActivated);
        GC.KeepAlive(_folderChanged);
    }

    /// <summary>Rethrows a callback failure on the managed event pump.</summary>
    internal void ThrowIfFailed() => _failure?.Throw();

    /// <summary>Adds a completed root tree without recreating or changing the name entry.</summary>
    /// <param name="rootTree">The tree widget created on the GTK owner thread.</param>
    internal void AttachRootTree(nint rootTree)
    {
        NativeMethods.PackBox(_content, rootTree, 1, 1, 0);
        NativeMethods.ReorderBoxChild(_content, rootTree, 0);
        NativeMethods.ShowAll(rootTree);
    }

    /// <summary>Combines the entry and native selection into folder paths.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <param name="selected">The native selected paths.</param>
    /// <returns>The resulting paths.</returns>
    internal List<string> GetSelection(nint chooser, List<string> selected)
        => CaptureSelection(chooser, selected, () => new(selected), static () => true, out _, out _)?.Invoke(static () => false) ?? [];

    /// <summary>Captures GTK state while deferring filesystem path traversal to a worker.</summary>
    /// <param name="chooser">The chooser owned by the calling thread.</param>
    /// <param name="selected">The captured native paths.</param>
    /// <param name="getSelectedNames">Reads the current native selection.</param>
    /// <param name="isCurrent">Checks whether this response still owns the capture.</param>
    /// <param name="state">The native folder and entry text used for the resolver.</param>
    /// <param name="reconciled">Whether navigation replaced an older native selection.</param>
    /// <returns>A resolver containing only immutable managed state.</returns>
    internal Func<Func<bool>, List<string>>? CaptureSelection(
        nint chooser,
        List<string> selected,
        Func<List<string>> getSelectedNames,
        Func<bool> isCurrent,
        out (string? Folder, string? Text) state,
        out bool reconciled)
    {
        var folder = CurrentFolder(chooser);
        selected = NormalizeTreeSelection(selected, folder);
        var navigation = folder is null ? GtkFolderNavigationResult.Unchanged : ReconcileNavigation(folder, selected, getSelectedNames, isCurrent);
        reconciled = navigation == GtkFolderNavigationResult.Reconciled;
        if (navigation == GtkFolderNavigationResult.Superseded || !isCurrent())
        {
            state = default;
            return null;
        }

        var text = Marshal.PtrToStringUTF8(NativeMethods.GetEntryText(_entry)) ?? string.Empty;
        state = (folder, text);
        if (!isCurrent())
        {
            return null;
        }

        if (reconciled && !_useEntry)
        {
            return _ => [folder!];
        }

        if (!_useEntry)
        {
            var snapshot = GetNativeSelection(folder, selected).ToArray();
            return _ => [.. snapshot];
        }

        if (text.Length == 0)
        {
            return _ => folder is not null ? [folder] : [];
        }

        var multiselect = _multiselect;
        return cancelled => GtkFolderEntryResolver.ResolveCancellable(text, folder, multiselect, cancelled);
    }

    /// <summary>Observes the clear before ordinary selection handlers run.</summary>
    /// <param name="hint">The unused signal invocation hint.</param>
    /// <param name="count">The number of signal parameters.</param>
    /// <param name="values">The signal parameters, beginning with the chooser.</param>
    /// <param name="data">The rooted managed observer.</param>
    /// <returns>One to keep the hook installed until the clear completes.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int ObserveClearEmission(nint hint, uint count, nint values, nint data)
    {
        var entry = (GtkFolderNameEntry)GCHandle.FromIntPtr(data).Target!;
        try
        {
            if (count != 0 && NativeMethods.GetValueObject(values) == entry._chooser && entry._clearingSelection)
            {
                var revision = entry.Revision;
                var selected = ReadNativeSelection(entry._chooser);
                var folder = selected.Count == 1 ? CurrentFolder(entry._chooser) : null;
                if (entry.Revision == revision &&
                    (selected.Count == 0 || (selected.Count == 1 && FolderDialogNameSyntax.SameUnixFolder(selected[0], folder))))
                {
                    entry._clearReportedEmpty = true;
                }
            }
        }
        catch (Exception exception)
        {
            entry._failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        return 1;
    }

    /// <summary>Releases a clear observer after GLib has finished with it.</summary>
    /// <param name="data">The rooted managed observer.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void ReleaseClearObserver(nint data) => GCHandle.FromIntPtr(data).Free();

    /// <summary>Gets and releases the chooser's current folder.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <returns>The current folder, if available.</returns>
    private static string? CurrentFolder(nint chooser)
    {
        var pointer = NativeMethods.GetCurrentFolder(chooser);
        if (pointer == 0)
        {
            return null;
        }

        try
        {
            return GtkFileSystemPath.Decode(pointer);
        }
        finally
        {
            NativeMethods.Free(pointer);
        }
    }

    /// <summary>Reads and releases the GTK selection list.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <returns>The selected paths.</returns>
    private static List<string> ReadNativeSelection(nint chooser)
    {
        var selected = new List<string>();
        var list = NativeMethods.GetFileNames(chooser);
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                selected.Add(GtkFileSystemPath.Decode(Marshal.ReadIntPtr(node)));
            }
        }
        finally
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                NativeMethods.Free(Marshal.ReadIntPtr(node));
            }

            NativeMethods.FreeList(list);
        }

        return selected;
    }

    /// <summary>Checks whether every selected path belongs to the observed chooser folder.</summary>
    /// <param name="folder">The chooser folder.</param>
    /// <param name="selected">The native selected paths.</param>
    /// <returns>Whether every path is a direct child.</returns>
    private static bool IsChildSelection(string folder, List<string> selected) => selected.TrueForAll(path => FolderDialogNameSyntax.SameUnixFolder(
        Path.GetDirectoryName(FolderDialogNameSyntax.TrimTrailingSeparators(path)),
        folder));

    /// <summary>Checks whether the selection still represents the state being cleared.</summary>
    /// <param name="folder">The current folder.</param>
    /// <param name="selected">The old selection.</param>
    /// <param name="current">The observed selection.</param>
    /// <returns>Whether the selection is unchanged or cleared.</returns>
    private static bool MatchesClearedSelection(string folder, List<string> selected, List<string> current) =>
        current.Count == 0 || (current.Count == 1 && FolderDialogNameSyntax.SameUnixFolder(current[0], folder)) ||
        current.SequenceEqual(selected, StringComparer.Ordinal);

    /// <summary>Checks for GTK's empty or current-folder selection.</summary>
    /// <param name="selected">The native selection.</param>
    /// <param name="folder">The current native folder.</param>
    /// <returns>Whether no child is selected.</returns>
    private static bool IsEmptySelection(List<string> selected, string? folder) =>
        selected.Count == 0 || (selected.Count == 1 && FolderDialogNameSyntax.SameUnixFolder(selected[0], folder));

    /// <summary>Checks whether two selections contain the same path occurrences in any order.</summary>
    /// <param name="previous">The formerly observed selection, if any.</param>
    /// <param name="selected">The current selection notification.</param>
    /// <returns>Whether the selections contain the same paths with the same multiplicity.</returns>
    private static bool MatchesPreviousSelection(List<string>? previous, List<string> selected)
    {
        if (previous is null || previous.Count != selected.Count)
        {
            return false;
        }

        if (previous.SequenceEqual(selected, StringComparer.Ordinal))
        {
            return true;
        }

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var path in previous)
        {
            _ = counts.TryGetValue(path, out var count);
            counts[path] = count + 1;
        }

        foreach (var path in selected)
        {
            if (!counts.TryGetValue(path, out var count) || count == 0)
            {
                return false;
            }

            counts[path] = count - 1;
        }

        return true;
    }

    /// <summary>Removes a known stale selection before constructing an acceptance snapshot.</summary>
    /// <param name="selected">The selected native paths.</param>
    /// <param name="folder">The current folder.</param>
    /// <returns>The original selection or an empty selection for the current folder.</returns>
    private List<string> NormalizeTreeSelection(List<string> selected, string? folder) =>
        IsStaleTreeSelection(selected, folder) ? [] : selected;

    /// <summary>Resolves the native selection while retaining a deselected name hint.</summary>
    /// <param name="folder">The chooser's current folder.</param>
    /// <param name="selected">The native selected paths.</param>
    /// <returns>The resulting paths.</returns>
    private List<string> GetNativeSelection(string? folder, List<string> selected)
    {
        if (_lastSelected is { Count: > 0 } && folder is not null &&
            FolderDialogNameSyntax.SameUnixFolder(Path.GetDirectoryName(FolderDialogNameSyntax.TrimTrailingSeparators(_lastSelected[0])), folder) &&
            (selected.Count == 0 || (selected.Count == 1 && FolderDialogNameSyntax.SameUnixFolder(selected[0], folder))))
        {
            return new(_lastSelected);
        }

        if (selected.Count == 0 && folder is not null)
        {
            selected.Add(folder);
        }

        return selected;
    }

    /// <summary>Reconciles navigation observed before its GTK notification.</summary>
    /// <param name="folder">The current native folder.</param>
    /// <param name="selected">The native selected paths.</param>
    /// <param name="getSelectedNames">Reads the native selection again after callbacks.</param>
    /// <param name="isCurrent">Checks whether this response remains current.</param>
    /// <returns>The reconciliation outcome.</returns>
    private GtkFolderNavigationResult ReconcileNavigation(string folder, List<string> selected, Func<List<string>> getSelectedNames, Func<bool> isCurrent)
    {
        if (_currentFolder is null)
        {
            _currentFolder = folder;
            return GtkFolderNavigationResult.Unchanged;
        }

        if (FolderDialogNameSyntax.SameUnixFolder(folder, _currentFolder))
        {
            return GtkFolderNavigationResult.Unchanged;
        }

        if (selected.Count > 0 && IsChildSelection(folder, selected))
        {
            _currentFolder = folder;
            UpdateSelection(selected);
            return GtkFolderNavigationResult.Unchanged;
        }

        UpdateFolder(folder);
        if (!isCurrent())
        {
            return GtkFolderNavigationResult.Superseded;
        }

        if (_useEntry)
        {
            return GtkFolderNavigationResult.Reconciled;
        }

        if (!NavigationStateIsCurrent(folder, selected, getSelectedNames, isCurrent))
        {
            return GtkFolderNavigationResult.Superseded;
        }

        var entryRevision = _entryEditRevision;
        ClearNativeSelection();
        return CheckSelectionAfterClear(folder, selected, getSelectedNames, isCurrent, entryRevision);
    }

    /// <summary>Observes a fresh selection that arrived while GTK was clearing the old one.</summary>
    /// <param name="folder">The reconciled folder.</param>
    /// <param name="selected">The selection being cleared.</param>
    /// <param name="getSelectedNames">Reads the current native selection.</param>
    /// <param name="isCurrent">Checks whether the response remains current.</param>
    /// <param name="entryRevision">The entry-edit revision before clearing.</param>
    /// <returns>The reconciliation outcome.</returns>
    private GtkFolderNavigationResult CheckSelectionAfterClear(
        string folder,
        List<string> selected,
        Func<List<string>> getSelectedNames,
        Func<bool> isCurrent,
        long entryRevision)
    {
        if (!isCurrent())
        {
            return GtkFolderNavigationResult.Superseded;
        }

        var observedEntryRevision = _entryEditRevision;
        var selectionRevision = _selectionRevision;
        var current = getSelectedNames();
        if (!ClearSnapshotIsCurrent(isCurrent, observedEntryRevision, selectionRevision))
        {
            return GtkFolderNavigationResult.Superseded;
        }

        var currentFolder = CurrentFolder(_chooser);
        return string.Equals(currentFolder, folder, StringComparison.Ordinal) && ClearSnapshotIsCurrent(isCurrent, observedEntryRevision, selectionRevision)
            ? ResolveSelectionAfterClear(folder, selected, current, observedEntryRevision == entryRevision)
            : GtkFolderNavigationResult.Superseded;
    }

    /// <summary>Resolves a stable selection observed after a native clear.</summary>
    /// <param name="folder">The current folder.</param>
    /// <param name="selected">The old selection.</param>
    /// <param name="current">The observed selection.</param>
    /// <param name="entryUnchanged">Whether no entry edit occurred during the clear.</param>
    /// <returns>The reconciliation outcome.</returns>
    private GtkFolderNavigationResult ResolveSelectionAfterClear(string folder, List<string> selected, List<string> current, bool entryUnchanged)
    {
        if (MatchesClearedSelection(folder, selected, current))
        {
            return entryUnchanged || _useEntry
                ? GtkFolderNavigationResult.Reconciled
                : GtkFolderNavigationResult.Superseded;
        }

        if (!entryUnchanged)
        {
            return GtkFolderNavigationResult.Superseded;
        }

        if (_useEntry || _lastSelected?.SequenceEqual(current, StringComparer.Ordinal) != true)
        {
            UpdateSelection(current);
        }

        return GtkFolderNavigationResult.Superseded;
    }

    /// <summary>Checks that a post-clear read still belongs to the same chooser state.</summary>
    /// <param name="isCurrent">Checks response ownership.</param>
    /// <param name="entryRevision">The entry-edit revision.</param>
    /// <param name="selectionRevision">The selection revision.</param>
    /// <returns>Whether the observation remains current.</returns>
    private bool ClearSnapshotIsCurrent(Func<bool> isCurrent, long entryRevision, long selectionRevision) =>
        isCurrent() && entryRevision == _entryEditRevision && selectionRevision == _selectionRevision;

    /// <summary>Checks chooser state after callbacks before clearing the old selection.</summary>
    /// <param name="folder">The reconciled folder.</param>
    /// <param name="selected">The original native selection.</param>
    /// <param name="getSelectedNames">Reads the current native selection.</param>
    /// <param name="isCurrent">Checks whether the response remains current.</param>
    /// <returns>Whether the original state still owns the selection.</returns>
    private bool NavigationStateIsCurrent(string folder, List<string> selected, Func<List<string>> getSelectedNames, Func<bool> isCurrent)
    {
        if (!isCurrent())
        {
            return false;
        }

        var selectionRevision = _selectionRevision;
        var current = getSelectedNames();
        if (!isCurrent() || selectionRevision != _selectionRevision || !current.SequenceEqual(selected, StringComparer.Ordinal))
        {
            return false;
        }

        return string.Equals(CurrentFolder(_chooser), folder, StringComparison.Ordinal) && isCurrent() && selectionRevision == _selectionRevision;
    }

    /// <summary>Clears stale native selection without treating it as a user deselection.</summary>
    private unsafe void ClearNativeSelection()
    {
        var previous = _clearingSelection;
        var previousEmpty = _clearReportedEmpty;
        _clearingSelection = true;
        _clearReportedEmpty = false;
        uint signal = 0;
        GCHandle handle = default;
        nuint hook = 0;
        try
        {
            signal = NativeMethods.LookupSignal("selection-changed", NativeMethods.GetFileChooserType());
            if (signal != 0)
            {
                handle = GCHandle.Alloc(this);
                hook = NativeMethods.AddEmissionHook(
                    signal,
                    0,
                    (nint)(delegate* unmanaged[Cdecl]<nint, uint, nint, nint, int>)&ObserveClearEmission,
                    GCHandle.ToIntPtr(handle),
                    (nint)(delegate* unmanaged[Cdecl]<nint, void>)&ReleaseClearObserver);
            }

            NativeMethods.UnselectAllFolders(_chooser);
        }
        finally
        {
            try
            {
                if (hook != 0)
                {
                    NativeMethods.RemoveEmissionHook(signal, hook);
                }
                else if (handle.IsAllocated)
                {
                    handle.Free();
                }
            }
            finally
            {
                _clearingSelection = previous;
                _clearReportedEmpty = previous && (previousEmpty || _clearReportedEmpty);
            }
        }
    }

    /// <summary>Reflects a native child selection in the entry.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <param name="data">The unused callback data.</param>
    private void OnSelectionChanged(nint chooser, nint data)
    {
        Revision++;
        _selectionRevision++;
        var revision = Revision;
        try
        {
            var selected = ReadNativeSelection(chooser);
            if (Revision != revision)
            {
                return;
            }

            var folder = selected.Count == 0 ? null : CurrentFolder(chooser);
            if (Revision == revision)
            {
                ApplySelectionNotification(selected, folder);
            }
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Reflects a stable native selection notification.</summary>
    /// <param name="selected">The selected native paths.</param>
    /// <param name="folder">The native current folder.</param>
    private void ApplySelectionNotification(List<string> selected, string? folder)
    {
        // GTK can report the current folder itself while its initial model loads.
        if (IsEmptySelection(selected, folder))
        {
            _nativeSelectionPresent = false;
            _treeSourceSelectionUnchanged = false;
            if (_clearingSelection)
            {
                _clearReportedEmpty = true;
            }

            return;
        }

        if (_clearingSelection && !_clearReportedEmpty)
        {
            return;
        }

        var revision = Revision;
        var stale = IsIgnoredSelection(selected, folder);
        if (Revision != revision || stale)
        {
            return;
        }

        if (folder is not null && IsChildSelection(folder, selected))
        {
            _currentFolder = folder;
        }

        if (_treeNavigationTarget is not null)
        {
            _treeNavigationTarget = null;
            _treeNavigationGeneration++;
            _treeSourceSelectionUnchanged = false;
        }

        _meaningfulSelectionRevision++;
        _nativeSelectionPresent = true;
        UpdateSelection(selected);
    }

    /// <summary>Checks whether a notification repeats an unchanged or stale tree selection.</summary>
    /// <param name="selected">The notified selection.</param>
    /// <param name="folder">The native current folder.</param>
    /// <returns>Whether this notification should leave the current user intent intact.</returns>
    private bool IsIgnoredSelection(List<string> selected, string? folder) =>
        IsUnchangedTreeSourceSelection(selected, folder) || IsPreviousFolderSelection(selected, folder);

    /// <summary>Recognizes a repeated source selection that remained unchanged after a tree click.</summary>
    /// <param name="selected">The notified selection.</param>
    /// <param name="folder">The native current folder.</param>
    /// <returns>Whether this is the same observed selection in the preceding browse folder.</returns>
    private bool IsUnchangedTreeSourceSelection(List<string> selected, string? folder) =>
        _treeSourceSelectionUnchanged && !_treeNavigationCommitted && _treeNavigationTarget is not null &&
        folder is not null && FolderDialogNameSyntax.SameUnixFolder(folder, _currentFolder) &&
        !FolderDialogNameSyntax.SameUnixFolder(folder, _treeNavigationTarget) &&
        MatchesPreviousSelection(_previousFolderSelection, selected) && IsBrowsing();

    /// <summary>Checks whether a selection repeats the previous folder's observed selection.</summary>
    /// <param name="selected">The notified selection.</param>
    /// <param name="folder">The current native folder.</param>
    /// <returns>Whether the selection is stale in the known browse view.</returns>
    private bool IsPreviousFolderSelection(List<string> selected, string? folder) =>
        folder is not null && IsPreviousSelectionContext(folder) && MatchesPreviousSelection(_previousFolderSelection, selected) &&
        !IsChildSelection(folder, selected) && IsBrowsing();

    /// <summary>Checks whether the chooser is reporting the destination before or after its folder notification.</summary>
    /// <param name="folder">The current native chooser folder.</param>
    /// <returns>Whether a preceding-folder selection can be stale in this context.</returns>
    private bool IsPreviousSelectionContext(string folder) =>
        (FolderDialogNameSyntax.SameUnixFolder(folder, _currentFolder) &&
            (_useEntry || (_treeNavigationCommitted && FolderDialogNameSyntax.SameUnixFolder(folder, _treeNavigationTarget)))) ||
        (!_treeNavigationCommitted && _treeNavigationTarget is not null &&
            FolderDialogNameSyntax.SameUnixFolder(folder, _treeNavigationTarget) &&
            !FolderDialogNameSyntax.SameUnixFolder(folder, _currentFolder));

    /// <summary>Checks for GTK's ordinary folder list and path bar.</summary>
    /// <returns>Whether the known chooser widgets show the browse view.</returns>
    private bool IsBrowsing()
    {
        var widget = FindChooserWidget();
        if (widget == 0)
        {
            return false;
        }

        var type = NativeMethods.GetFileChooserWidgetType();
        var header = NativeMethods.GetWidgetTemplateChild(widget, type, "browse_header_stack");
        var files = NativeMethods.GetWidgetTemplateChild(widget, type, "browse_files_stack");
        var stackType = NativeMethods.GetStackType();
        if (header == 0 || files == 0 ||
            NativeMethods.IsInstanceOf(header, stackType) == 0 || NativeMethods.IsInstanceOf(files, stackType) == 0 ||
            NativeMethods.FindObjectProperty(Marshal.ReadIntPtr(widget), "search-mode") == 0)
        {
            return false;
        }

        // Recent has no current folder. Check search-mode too because GTK can emit
        // selection changes while switching views, before the stacks reflect the mode.
        NativeMethods.GetBooleanProperty(widget, "search-mode", out var search, 0);
        return search == 0 &&
            string.Equals(Marshal.PtrToStringUTF8(NativeMethods.GetStackVisibleChildName(header)), "pathbar", StringComparison.Ordinal) &&
            string.Equals(Marshal.PtrToStringUTF8(NativeMethods.GetStackVisibleChildName(files)), "list", StringComparison.Ordinal);
    }

    /// <summary>Remembers the prior folder selection before recording navigation.</summary>
    /// <param name="folder">The newly observed folder.</param>
    private void RememberFolderChange(string folder)
    {
        if (_currentFolder is not null && _lastSelected is { Count: > 0 })
        {
            _previousFolderSelection = IsChildSelection(_currentFolder, _lastSelected) ? _lastSelected : null;
        }

        _currentFolder = folder;
    }

    /// <summary>Updates the displayed name when the user navigates to another folder.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <param name="data">The unused callback data.</param>
    private void OnFolderChanged(nint chooser, nint data)
    {
        Revision++;
        try
        {
            var folder = CurrentFolder(chooser);
            if (_treeNavigationTarget is { } target && folder is not null)
            {
                if (FolderDialogNameSyntax.SameUnixFolder(folder, target))
                {
                    _treeNavigationCommitted = true;
                }
                else
                {
                    _treeNavigationTarget = null;
                    _treeNavigationGeneration++;
                }
            }

            UpdateFolder(folder);
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Identifies and consumes a successful completion of the startup request.</summary>
    /// <returns>Whether the current folder came from the original request.</returns>
    private bool ObserveInitialFolder()
    {
        if (_initialFolderFile == 0)
        {
            return false;
        }

        // GTK 3 stores the requested GFile itself on success. A fallback or a later
        // request for the same path uses a different object. Hold our reference so
        // the address cannot be reused if the original request fails or is cancelled.
        var current = NativeMethods.GetCurrentFolderFile(_chooser);
        if (current == 0)
        {
            return false;
        }

        var isInitialFolder = current == _initialFolderFile;
        UnsafeNativeMethods.Unref(current);
        if (isInitialFolder)
        {
            ReleaseInitialFolderFile();
        }

        return isInitialFolder;
    }

    /// <summary>Releases the retained native request identity.</summary>
    private void ReleaseInitialFolderFile()
    {
        if (_initialFolderFile == 0)
        {
            return;
        }

        var file = _initialFolderFile;
        _initialFolderFile = 0;
        UnsafeNativeMethods.Unref(file);
    }

    /// <summary>Replaces stale name state when the chooser has navigated.</summary>
    /// <param name="folder">The newly observed folder, if known.</param>
    private void UpdateFolder(string? folder)
    {
        var initialFolder = ObserveInitialFolder();
        if (folder is null || FolderDialogNameSyntax.SameUnixFolder(folder, _currentFolder))
        {
            return;
        }

        var previous = _currentFolder;
        RememberFolderChange(folder);
        _nativeSelectionPresent = false;
        if (previous is null)
        {
            return;
        }

        var name = Path.GetFileName(FolderDialogNameSyntax.TrimTrailingSeparators(folder));
        _lastSelected = null;
        if (ShouldPreserveEntry(folder, initialFolder))
        {
            return;
        }

        _useEntry = false;
        _initialPreviewReplaced = true;
        SetEntryText(name.Length == 0 ? folder : name);
    }

    /// <summary>Checks whether the incoming folder change should retain the entry text.</summary>
    /// <param name="folder">The newly observed folder.</param>
    /// <param name="initialFolder">Whether the original startup request completed.</param>
    /// <returns>Whether the entry still owns the selection intent.</returns>
    private bool ShouldPreserveEntry(string folder, bool initialFolder) =>
        _useEntry && (initialFolder || (!_initialNameApplied && _entryEditRevision != 0) ||
            (_entryEditRevision != _treeNavigationEditRevision && FolderDialogNameSyntax.SameUnixFolder(folder, _treeNavigationTarget)));

    /// <summary>Records a native child selection in the displayed entry.</summary>
    /// <param name="selected">The selected child paths.</param>
    private void UpdateSelection(List<string> selected)
    {
        _previousFolderSelection = null;
        _lastSelected = new(selected);
        _useEntry = false;
        SetEntryText(FolderDialogNameSyntax.Format(selected));
    }

    /// <summary>Updates the entry while preserving reentrant edits made by another callback.</summary>
    /// <param name="text">The programmatic entry text.</param>
    private void SetEntryText(string text)
    {
        var previous = _updatingText;
        _updatingText = GetExpectedEntryText(text);
        try
        {
            NativeMethods.SetEntryText(_entry, text);
        }
        finally
        {
            _updatingText = previous;
        }
    }

    /// <summary>Applies GTK's entry buffer limits without changing the visible entry.</summary>
    /// <param name="text">The requested text.</param>
    /// <returns>The text expected from an unmodified programmatic update.</returns>
    private string GetExpectedEntryText(string text)
    {
        var buffer = NativeMethods.CreateEntryBuffer(0, 0);
        try
        {
            NativeMethods.SetEntryBufferMaxLength(buffer, NativeMethods.GetEntryMaxLength(_entry));
            NativeMethods.SetEntryBufferText(buffer, text, -1);
            return Marshal.PtrToStringUTF8(NativeMethods.GetEntryBufferText(buffer)) ?? string.Empty;
        }
        finally
        {
            UnsafeNativeMethods.Unref(buffer);
        }
    }

    /// <summary>Requests navigation from an activated folder entry.</summary>
    /// <param name="entry">The native entry.</param>
    /// <param name="data">The unused callback data.</param>
    private void OnEntryActivated(nint entry, nint data)
    {
        try
        {
            const int folderEntryActivate = 2;
            NativeMethods.Respond(_dialog, folderEntryActivate);
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Uses manually edited text instead of the native selection.</summary>
    /// <param name="entry">The native entry.</param>
    /// <param name="data">The unused callback data.</param>
    private void OnEntryChanged(nint entry, nint data)
    {
        Revision++;
        try
        {
            if (_updatingText is not null)
            {
                var text = Marshal.PtrToStringUTF8(NativeMethods.GetEntryText(entry)) ?? string.Empty;
                if (string.Equals(text, _updatingText, StringComparison.Ordinal))
                {
                    return;
                }
            }

            _entryEditRevision++;
            _treeSourceSelectionUnchanged = false;
            var folder = CurrentFolder(_chooser);
            RememberPendingTreeSelection(folder);
            if (folder is not null && !FolderDialogNameSyntax.SameUnixFolder(folder, _currentFolder))
            {
                RememberFolderChange(folder);
            }

            _useEntry = true;
            _lastSelected = null;
            ClearNativeSelection();
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Retains the old child selection when an edit precedes tree navigation completion.</summary>
    /// <param name="folder">The chooser's current folder.</param>
    private void RememberPendingTreeSelection(string? folder)
    {
        if (_treeNavigationTarget is null || _treeNavigationCommitted || folder is null ||
            FolderDialogNameSyntax.SameUnixFolder(folder, _treeNavigationTarget) ||
            !FolderDialogNameSyntax.SameUnixFolder(folder, _currentFolder) ||
            _lastSelected is not { Count: > 0 } selected || !IsChildSelection(folder, selected))
        {
            return;
        }

        _previousFolderSelection = new(selected);
    }
}
