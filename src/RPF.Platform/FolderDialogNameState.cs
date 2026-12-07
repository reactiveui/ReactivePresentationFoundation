// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Tracks the folder-name entry independently of the native folder chooser.</summary>
internal sealed class FolderDialogNameState
{
    /// <summary>The name was supplied or edited.</summary>
    private const int Entry = 0;

    /// <summary>The name represents the native selection.</summary>
    private const int Selection = 1;

    /// <summary>The name represents the current folder.</summary>
    private const int CurrentFolder = 2;

    /// <summary>The name is the untouched initial hint.</summary>
    private const int InitialEntry = 3;

    /// <summary>Whether multiple typed folder names can be submitted.</summary>
    private readonly bool _multiselect;

    /// <summary>Whether the native panel returns unresolved selection paths.</summary>
    private readonly bool _trackStaleSelection;

    /// <summary>Whether the native panel can resolve an initial alias outside the displayed folder.</summary>
    private readonly bool _allowResolvedInitialSelection;

    /// <summary>The most recently observed folder.</summary>
    private string? _folder;

    /// <summary>The folder containing the remembered selection.</summary>
    private string? _selectionFolder;

    /// <summary>The most recent native selection.</summary>
    private string[] _selection = [];

    /// <summary>Selection from the immediately preceding folder, when its paths were not resolved by the panel.</summary>
    private string[] _previousSelection = [];

    /// <summary>The origin of the current entry.</summary>
    private int _source;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogNameState"/> class.</summary>
    /// <param name="hint">Initial name or path to select.</param>
    /// <param name="initialDirectory">The initial folder, if specified.</param>
    /// <param name="multiselect">Whether multiple folder names can be submitted.</param>
    /// <param name="trackStaleSelection">Whether to recognize a prior folder's unresolved selection.</param>
    /// <param name="allowResolvedInitialSelection">Whether an initial native selection may be a resolved alias target outside the folder.</param>
    internal FolderDialogNameState(string hint, string? initialDirectory, bool multiselect = false, bool trackStaleSelection = false, bool allowResolvedInitialSelection = false)
    {
        var name = FolderDialogNameSyntax.InitialName(hint);
        UnixFileSystemPath.Validate(name);
        Text = name;
        _folder = initialDirectory;
        _multiselect = multiselect;
        _trackStaleSelection = trackStaleSelection;
        _allowResolvedInitialSelection = allowResolvedInitialSelection;
        _source = InitialEntry;
    }

    /// <summary>Initializes a new instance of the <see cref="FolderDialogNameState"/> class as a detached copy.</summary>
    /// <param name="source">The owner-thread state.</param>
    private FolderDialogNameState(FolderDialogNameState source)
    {
        Text = source.Text;
        _folder = source._folder;
        _selectionFolder = source._selectionFolder;
        _selection = (string[])source._selection.Clone();
        _previousSelection = (string[])source._previousSelection.Clone();
        _source = source._source;
        _multiselect = source._multiselect;
        _trackStaleSelection = source._trackStaleSelection;
        _allowResolvedInitialSelection = source._allowResolvedInitialSelection;
    }

    /// <summary>Gets the text displayed in the entry.</summary>
    internal string Text { get; private set; }

    /// <summary>Copies mutable entry state before background validation.</summary>
    /// <returns>A detached state instance.</returns>
    internal FolderDialogNameState Snapshot() => new(this);

    /// <summary>Updates the entry when the chooser navigates to a different folder.</summary>
    /// <param name="folder">The chooser's current folder.</param>
    internal void FolderChanged(string? folder)
    {
        UnixFileSystemPath.Validate(folder);
        if (folder is null || SamePath(_folder, folder))
        {
            return;
        }

        SetCurrentFolder(folder);
    }

    /// <summary>Updates the entry from the chooser selection.</summary>
    /// <param name="currentFolder">The chooser's current folder.</param>
    /// <param name="selected">The selected folder paths.</param>
    internal void SelectionChanged(string? currentFolder, string[] selected)
    {
        ArgumentNullException.ThrowIfNull(selected);
        UnixFileSystemPath.Validate(currentFolder);
        foreach (var path in selected)
        {
            UnixFileSystemPath.Validate(path);
        }

        ObserveSelectionFolder(currentFolder);
        var ownsSelection = false;

        if (selected.Length == 1 && SamePath(selected[0], currentFolder))
        {
            return;
        }

        if (ContainsPreviousSelection(selected))
        {
            var currentSelection = RemovePreviousFromMixedSelection(currentFolder, selected);
            if (ReferenceEquals(currentSelection, selected))
            {
                return;
            }

            selected = currentSelection;
            ownsSelection = true;
        }

        if (selected.Length == 0)
        {
            if (_source == Selection && !SamePath(_selectionFolder, currentFolder))
            {
                _selection = [];
                _selectionFolder = null;
                Text = DisplayName(currentFolder);
                _source = CurrentFolder;
            }

            return;
        }

        StoreSelection(currentFolder, selected, ownsSelection);
    }

    /// <summary>Records a user edit to the entry.</summary>
    /// <param name="text">The edited text.</param>
    /// <param name="currentFolder">The panel folder when the edit was made, if known.</param>
    internal void EntryChanged(string text, string? currentFolder = null)
    {
        UnixFileSystemPath.Validate(currentFolder);
        if (currentFolder is not null)
        {
            _folder = currentFolder;
        }

        Text = text;
        _source = Entry;
        _selection = [];
        _selectionFolder = null;
    }

    /// <summary>Resolves the entry or native selection to folder paths.</summary>
    /// <param name="currentFolder">The chooser's current folder.</param>
    /// <param name="nativeSelection">The chooser's current selection.</param>
    /// <param name="names">The resolved folders, or an empty array if invalid.</param>
    /// <returns>Whether a valid folder selection was resolved.</returns>
    internal bool TryResolve(string? currentFolder, string[] nativeSelection, out string[] names)
        => TryResolveCancellable(currentFolder, nativeSelection, static () => false, out names);

    /// <summary>Resolves a detached entry while allowing abandoned filesystem work to stop.</summary>
    /// <param name="currentFolder">The chooser's current folder.</param>
    /// <param name="nativeSelection">The captured native selection.</param>
    /// <param name="isCancelled">Whether the owning operation ended.</param>
    /// <param name="names">The resolved folders, or an empty array if invalid.</param>
    /// <returns>Whether a valid selection was resolved.</returns>
    internal bool TryResolveCancellable(string? currentFolder, string[] nativeSelection, Func<bool> isCancelled, out string[] names)
    {
        ArgumentNullException.ThrowIfNull(nativeSelection);
        ArgumentNullException.ThrowIfNull(isCancelled);
        ThrowIfCancelled(isCancelled);
        UnixFileSystemPath.Validate(currentFolder);
        ReconcileNavigation(currentFolder, nativeSelection);
        nativeSelection = RemovePreviousFromMixedSelection(currentFolder, nativeSelection);
        if (!TryObserveSelection(currentFolder, nativeSelection, isCancelled))
        {
            names = [];
            return false;
        }

        if (_source == Selection && SamePath(_selectionFolder, currentFolder))
        {
            return TryResolveSelection(currentFolder, nativeSelection, isCancelled, out names);
        }

        names = [];
        if (_source is Entry or InitialEntry)
        {
            UnixFileSystemPath.Validate(Text);
        }

        try
        {
            if ((_source is Entry or InitialEntry) && FolderDialogNameSyntax.TryParseQuotedNames(Text, out var entries))
            {
                return TryResolveEntries(entries, currentFolder, _multiselect, isCancelled, out names);
            }

            var path = ResolveEntryPath(currentFolder, isCancelled);

            ThrowIfCancelled(isCancelled);
            if (!UnixFileSystemPath.DirectoryExists(path, isCancelled))
            {
                ThrowIfCancelled(isCancelled);
                return false;
            }

            names = [Path.GetFullPath(path)];
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
        catch (PathTooLongException)
        {
            return false;
        }
    }

    /// <summary>Stops an abandoned operation before additional filesystem work.</summary>
    /// <param name="isCancelled">The cancellation check.</param>
    private static void ThrowIfCancelled(Func<bool> isCancelled)
    {
        if (!isCancelled())
        {
            return;
        }

        throw new OperationCanceledException();
    }

    /// <summary>Compares folder paths using the platform's usual case rules.</summary>
    /// <param name="first">The first path.</param>
    /// <param name="second">The second path.</param>
    /// <returns>Whether the paths are equal.</returns>
    private static bool SamePath(string? first, string? second) => string.Equals(
        first is null ? null : FolderDialogNameSyntax.TrimTrailingSeparators(first),
        second is null ? null : FolderDialogNameSyntax.TrimTrailingSeparators(second),
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>Checks that a nonempty selection consists of direct children of the current folder.</summary>
    /// <param name="folder">The current folder.</param>
    /// <param name="selected">The native selection.</param>
    /// <returns>Whether every selected path is a direct child.</returns>
    private static bool IsChildSelection(string folder, string[] selected)
    {
        if (selected.Length == 0)
        {
            return false;
        }

        foreach (var path in selected)
        {
            UnixFileSystemPath.Validate(path);
            if (string.IsNullOrEmpty(path) || !SamePath(Path.GetDirectoryName(FolderDialogNameSyntax.TrimTrailingSeparators(path)), folder))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks a direct-child path without allocating its parent directory.</summary>
    /// <param name="path">The reported child path.</param>
    /// <param name="folder">The current chooser folder.</param>
    /// <returns>Whether the reported path has this folder as its parent.</returns>
    private static bool IsDirectChild(string? path, string folder)
    {
        if (string.IsNullOrEmpty(path) || path.AsSpan().Contains('\0'))
        {
            return false;
        }

        var parent = Path.GetDirectoryName(TrimSeparators(path.AsSpan()));
        return parent.Equals(TrimSeparators(folder.AsSpan()), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    /// <summary>Trims redundant separators from a path without removing its root.</summary>
    /// <param name="path">The path to inspect.</param>
    /// <returns>The path without redundant trailing separators.</returns>
    private static ReadOnlySpan<char> TrimSeparators(ReadOnlySpan<char> path)
    {
        while (Path.EndsInDirectorySeparator(path))
        {
            var trimmed = Path.TrimEndingDirectorySeparator(path);
            if (trimmed.Length == path.Length)
            {
                break;
            }

            path = trimmed;
        }

        return path;
    }

    /// <summary>Gets a folder's display name, preserving filesystem roots.</summary>
    /// <param name="path">The folder path.</param>
    /// <returns>The name shown in the entry.</returns>
    private static string DisplayName(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return string.Empty;
        }

        var trimmed = FolderDialogNameSyntax.TrimTrailingSeparators(path);
        var name = Path.GetFileName(trimmed);
        return name.Length == 0 ? path : name;
    }

    /// <summary>Resolves and validates all explicitly quoted folder names.</summary>
    /// <param name="entries">The typed names.</param>
    /// <param name="currentFolder">The current directory for relative names.</param>
    /// <param name="multiselect">Whether to include every typed name.</param>
    /// <param name="isCancelled">Whether the operation was abandoned.</param>
    /// <param name="names">The complete resolved selection when valid.</param>
    /// <returns>Whether every name resolves to an existing directory.</returns>
    private static bool TryResolveEntries(string[] entries, string? currentFolder, bool multiselect, Func<bool> isCancelled, out string[] names)
    {
        var paths = new string[multiselect ? entries.Length : 1];
        for (var index = 0; index < paths.Length; index++)
        {
            ThrowIfCancelled(isCancelled);
            var entry = FolderDialogNameSyntax.ExpandEnvironmentVariablesCancellable(entries[index], isCancelled);
            var absolute = Path.IsPathFullyQualified(entry);
            if (!absolute && string.IsNullOrEmpty(currentFolder))
            {
                names = [];
                return false;
            }

            ThrowIfCancelled(isCancelled);
            var path = UnixFileSystemPath.ResolveEntryCancellable(entry, currentFolder, isCancelled);
            ThrowIfCancelled(isCancelled);
            if (!UnixFileSystemPath.DirectoryExists(path, isCancelled))
            {
                ThrowIfCancelled(isCancelled);
                names = [];
                return false;
            }

            paths[index] = path;
        }

        names = paths;
        return true;
    }

    /// <summary>Records a valid direct-child selection observed before its notification.</summary>
    /// <param name="currentFolder">The chooser's current folder.</param>
    /// <param name="nativeSelection">The chooser's current selection.</param>
    /// <param name="isCancelled">Whether the operation was abandoned.</param>
    /// <returns>Whether an observed selection is valid, or no selection needed recording.</returns>
    private bool TryObserveSelection(string? currentFolder, string[] nativeSelection, Func<bool> isCancelled)
    {
        if ((_source is not (CurrentFolder or InitialEntry)) || currentFolder is null ||
            (!IsChildSelection(currentFolder, nativeSelection) && !IsInitialFolderAndChildren(currentFolder, nativeSelection) &&
             !IsResolvedInitialSelection(currentFolder, nativeSelection)))
        {
            return true;
        }

        foreach (var selected in nativeSelection)
        {
            ThrowIfCancelled(isCancelled);
            var exists = Directory.Exists(selected);
            ThrowIfCancelled(isCancelled);
            if (!exists)
            {
                return false;
            }
        }

        SelectionChanged(currentFolder, nativeSelection);
        return true;
    }

    /// <summary>Recognizes an initial multi-selection consisting of the current folder and its children.</summary>
    /// <param name="folder">The displayed folder.</param>
    /// <param name="selection">The native paths.</param>
    /// <returns>Whether the report contains the folder and at least one direct child only.</returns>
    private bool IsInitialFolderAndChildren(string folder, string[] selection)
    {
        if (_source != InitialEntry || selection.Length < 2)
        {
            return false;
        }

        var hasFolder = false;
        var hasChild = false;
        foreach (var path in selection)
        {
            UnixFileSystemPath.Validate(path);
            if (SamePath(path, folder))
            {
                hasFolder = true;
            }
            else if (!string.IsNullOrEmpty(path) && SamePath(Path.GetDirectoryName(FolderDialogNameSyntax.TrimTrailingSeparators(path)), folder))
            {
                hasChild = true;
            }
            else
            {
                return false;
            }
        }

        return hasFolder && hasChild;
    }

    /// <summary>Recognizes an initial native selection whose alias target may be outside the displayed folder.</summary>
    /// <param name="folder">The displayed folder.</param>
    /// <param name="selection">The native paths.</param>
    /// <returns>Whether these paths can be initial resolved-alias targets.</returns>
    private bool IsResolvedInitialSelection(string folder, string[] selection)
    {
        if (!_allowResolvedInitialSelection || _source != InitialEntry || selection.Length == 0)
        {
            return false;
        }

        if (selection.Length == 1 && SamePath(selection[0], folder))
        {
            return false;
        }

        foreach (var path in selection)
        {
            UnixFileSystemPath.Validate(path);
            if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reconciles the entry and selection with the folder observed at acceptance.</summary>
    /// <param name="folder">The current folder.</param>
    /// <param name="selection">The current native selection.</param>
    private void ReconcileNavigation(string? folder, string[] selection)
    {
        var previous = _source == Selection ? _selectionFolder : _folder;
        if (folder is null || SamePath(previous, folder))
        {
            return;
        }

        foreach (var path in selection)
        {
            UnixFileSystemPath.Validate(path);
        }

        SetCurrentFolder(folder);
        SelectionChanged(folder, selection);
    }

    /// <summary>Replaces a prior selection with the current navigation destination.</summary>
    /// <param name="folder">The current folder.</param>
    private void SetCurrentFolder(string folder)
    {
        _previousSelection = _trackStaleSelection && _source == Selection ? _selection : [];
        _folder = folder;
        _selection = [];
        _selectionFolder = null;
        Text = DisplayName(folder);
        _source = CurrentFolder;
    }

    /// <summary>Records navigation first when a selection notification arrives before its folder notification.</summary>
    /// <param name="folder">The folder reported alongside the selection.</param>
    private void ObserveSelectionFolder(string? folder)
    {
        if (!_trackStaleSelection || _source != Selection || folder is null || SamePath(_selectionFolder, folder))
        {
            return;
        }

        SetCurrentFolder(folder);
    }

    /// <summary>Records the current selection while retaining ownership of a filtered copy.</summary>
    /// <param name="folder">The chooser's current folder.</param>
    /// <param name="selected">The selected paths.</param>
    /// <param name="ownsSelection">Whether the paths are already a detached copy.</param>
    private void StoreSelection(string? folder, string[] selected, bool ownsSelection)
    {
        _selection = ownsSelection ? selected : (string[])selected.Clone();
        _selectionFolder = folder;
        if (folder is not null)
        {
            _folder = folder;
        }

        Text = FolderDialogNameSyntax.Format(selected);
        _source = Selection;
    }

    /// <summary>Validates and copies the current or remembered native selection.</summary>
    /// <param name="currentFolder">The chooser's current folder.</param>
    /// <param name="nativeSelection">The current native selection.</param>
    /// <param name="isCancelled">Whether the operation was abandoned.</param>
    /// <param name="names">The selected names when valid.</param>
    /// <returns>Whether the selection exists.</returns>
    private bool TryResolveSelection(string? currentFolder, string[] nativeSelection, Func<bool> isCancelled, out string[] names)
    {
        var transient = nativeSelection.Length == 0 || (nativeSelection.Length == 1 && SamePath(nativeSelection[0], currentFolder)) || ContainsPreviousSelection(nativeSelection);
        var selection = transient ? _selection : nativeSelection;
        foreach (var name in selection)
        {
            ThrowIfCancelled(isCancelled);
            UnixFileSystemPath.Validate(name);
            if (!UnixFileSystemPath.DirectoryExists(name, isCancelled))
            {
                ThrowIfCancelled(isCancelled);
                names = [];
                return false;
            }
        }

        if (!transient)
        {
            var text = FolderDialogNameSyntax.Format(selection);
            _selection = (string[])selection.Clone();
            Text = text;
        }

        names = (string[])selection.Clone();
        return names.Length != 0;
    }

    /// <summary>Checks whether a report contains a selection from the preceding folder.</summary>
    /// <param name="selected">The native paths.</param>
    /// <returns>Whether a previously selected path is still present.</returns>
    private bool ContainsPreviousSelection(string[] selected)
    {
        foreach (var path in selected)
        {
            foreach (var previous in _previousSelection)
            {
                if (SamePath(path, previous))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Retains new direct children when a report also contains known previous-folder paths.</summary>
    /// <param name="folder">The current chooser folder.</param>
    /// <param name="selected">The reported native selection.</param>
    /// <returns>A filtered selection, or the original report when it is ambiguous.</returns>
    private string[] RemovePreviousFromMixedSelection(string? folder, string[] selected)
    {
        if (_source == Entry || folder is null || selected.Length < 2 || _previousSelection.Length == 0 || !ContainsPreviousSelection(selected))
        {
            return selected;
        }

        var count = CountCurrentChildren(folder, selected);
        if (count <= 0)
        {
            return selected;
        }

        var current = new string[count];
        var index = 0;
        foreach (var path in selected)
        {
            if (!IsPreviousSelection(path))
            {
                current[index] = path;
                index++;
            }
        }

        return current;
    }

    /// <summary>Counts unambiguous new children while leaving external selections untouched.</summary>
    /// <param name="folder">The current chooser folder.</param>
    /// <param name="selected">The reported native selection.</param>
    /// <returns>The child count, or minus one when the report contains an external path.</returns>
    private int CountCurrentChildren(string folder, string[] selected)
    {
        var count = 0;
        foreach (var path in selected)
        {
            if (IsPreviousSelection(path))
            {
                continue;
            }

            if (!IsDirectChild(path, folder))
            {
                return -1;
            }

            count++;
        }

        return count;
    }

    /// <summary>Checks whether a path belongs to the preceding folder's recorded selection.</summary>
    /// <param name="path">The reported path.</param>
    /// <returns>Whether the path was previously selected.</returns>
    private bool IsPreviousSelection(string path)
    {
        foreach (var previous in _previousSelection)
        {
            if (SamePath(path, previous))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Combines the current folder and the typed entry where needed.</summary>
    /// <param name="currentFolder">The chooser's current folder.</param>
    /// <param name="isCancelled">Whether the operation was abandoned.</param>
    /// <returns>The candidate path, if one can be constructed.</returns>
    private string? ResolveEntryPath(string? currentFolder, Func<bool> isCancelled) =>
        _source == CurrentFolder || Text.Length == 0 ? currentFolder : UnixFileSystemPath.ResolveEntryCancellable(
            FolderDialogNameSyntax.ExpandEnvironmentVariablesCancellable(Text, isCancelled),
            currentFolder,
            isCancelled);
}
