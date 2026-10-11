// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;

namespace Microsoft.Win32;

/// <summary>Keeps a folder acceptance transaction attached to the active GTK modal frame.</summary>
/// <param name="dialog">The owner-thread native chooser.</param>
/// <param name="entry">The owner-thread folder entry.</param>
/// <param name="getSelectedNames">Reads native selection on the owner thread.</param>
/// <param name="dereferenceLinks">Whether to resolve selected directory links.</param>
/// <param name="getTimestamp">Optional monotonic timestamp source.</param>
/// <param name="createTreeProbe">Optional tree-target validation worker factory.</param>
internal sealed class GtkFolderAcceptanceSession(
    nint dialog,
    GtkFolderNameEntry entry,
    Func<List<string>> getSelectedNames,
    bool dereferenceLinks,
    Func<long>? getTimestamp = null,
    Func<string, GtkFolderAcceptanceProbe>? createTreeProbe = null) : IDisposable
{
    /// <summary>The standard GTK affirmative response.</summary>
    private const int Accept = -3;

    /// <summary>The custom affirmative folder response.</summary>
    private const int FolderAccept = 1;

    /// <summary>The custom folder entry activation response.</summary>
    private const int FolderEntryActivate = 2;

    /// <summary>Bounds retries when callbacks change the selection during its initial read.</summary>
    private const int SelectionReadAttempts = 3;

    /// <summary>Bounds a response waiting for a native navigation that may never report failure.</summary>
    private static readonly TimeSpan TreeNavigationTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Reads monotonic timestamps for the native-navigation wait.</summary>
    private readonly Func<long> _getTimestamp = getTimestamp ?? Stopwatch.GetTimestamp;

    /// <summary>Creates the independent filesystem validator for a tree target.</summary>
    private readonly Func<string, GtkFolderAcceptanceProbe> _createTreeProbe = createTreeProbe ?? (static target => new([target], false));

    /// <summary>The current cancellable acceptance operation.</summary>
    private GtkFolderAcceptanceProbe? _pending;

    /// <summary>The tree navigation that owns a deferred affirmative response.</summary>
    private TreeNavigationWait? _treeWait;

    /// <summary>The tree request whose accepted response is being replayed.</summary>
    private (long Generation, long Edit, long Selection)? _treeReplay;

    /// <summary>Identifies the latest native response or disposal.</summary>
    private long _responseGeneration;

    /// <summary>Whether this session no longer accepts responses.</summary>
    private bool _disposed;

    /// <summary>Whether the current response came from activating the folder entry.</summary>
    private bool _entryActivation;

    /// <summary>The entry generation captured before validation.</summary>
    private long _revision;

    /// <summary>The raw native navigation and entry state.</summary>
    private (string? Folder, string? Text) _capturedState;

    /// <summary>The native selected paths captured before validation.</summary>
    private string[] _capturedNames = [];

    /// <summary>The typed-name intent that may survive harmless startup notifications.</summary>
    private (long Edit, long Selection, long Tree)? _capturedEntryIntent;

    /// <summary>Gets the validated selection after completion, or null for invalid input.</summary>
    internal string[]? AcceptedSelection { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        _disposed = true;
        _responseGeneration++;
        CancelPending();
    }

    /// <summary>Checks whether asynchronous validation still owns a deferred response.</summary>
    /// <returns>Whether a validation or navigation wait remains pending.</returns>
    internal bool IsResponsePending() => _pending is not null || _treeWait is not null;

    /// <summary>Defers affirmative responses while leaving cancellation connected.</summary>
    /// <param name="value">The native response identifier.</param>
    /// <returns>Whether the modal frame may finish immediately.</returns>
    internal bool FilterResponse(int value)
    {
        var generation = ++_responseGeneration;
        if (value is not (FolderAccept or FolderEntryActivate or Accept))
        {
            CancelPending();
            return true;
        }

        if (_disposed)
        {
            return false;
        }

        _entryActivation = value == FolderEntryActivate;
        return StartAffirmativeResponse(generation);
    }

    /// <summary>Consumes validation only while the captured native state still matches.</summary>
    /// <returns>The affirmative response after validation, or null while still waiting.</returns>
    internal int? CompleteResponse() => _treeWait is { } treeWait ? CompleteTreeNavigation(treeWait) : CompletePendingResponse();

    /// <summary>Checks whether the final selection still matches the resolver's input.</summary>
    /// <param name="names">The final native selection.</param>
    /// <param name="selectedNames">The resolver's native selection.</param>
    /// <param name="folder">The captured folder.</param>
    /// <param name="reconciled">Whether navigation cleared an older selection.</param>
    /// <returns>Whether the observations are compatible.</returns>
    private static bool SelectionMatches(string[] names, string[] selectedNames, string? folder, bool reconciled) =>
        names.SequenceEqual(selectedNames, StringComparer.Ordinal) ||
        (reconciled && (names.Length == 0 || (names.Length == 1 && FolderDialogNameSyntax.SameUnixFolder(names[0], folder))));

    /// <summary>Checks whether GTK reports no child selection for the given folder.</summary>
    /// <param name="names">The observed selection.</param>
    /// <param name="folder">The current folder.</param>
    /// <returns>Whether the observation represents the folder itself.</returns>
    private static bool IsFolderPlaceholder(IReadOnlyList<string> names, string? folder) =>
        names.Count == 0 || (names.Count == 1 && FolderDialogNameSyntax.SameUnixFolder(names[0], folder));

    /// <summary>Starts or defers validation for an affirmative response.</summary>
    /// <param name="generation">The current response generation.</param>
    /// <returns>Whether the modal frame may finish immediately.</returns>
    private bool StartAffirmativeResponse(long generation)
    {
        entry.ThrowIfFailed();
        CancelPending();
        if (DeferTreeNavigation())
        {
            return false;
        }

        _treeReplay = entry.CommittedTreeNavigation();
        Func<Func<bool>, List<string>>? selection;
        (string? Folder, string? Text) selectionState;
        string[] selectedNames;
        bool reconciled;
        var captureRevision = entry.Revision;
        var treeGeneration = entry.TreeNavigationGeneration;
        try
        {
            var selected = ReadStableSelection(generation, out captureRevision);
            if (selected is null)
            {
                return false;
            }

            if (DeferTreeNavigation())
            {
                return false;
            }

            captureRevision = entry.Revision;
            selectedNames = selected.ToArray();
            selection = entry.CaptureSelection(dialog, selected, getSelectedNames, () => IsCurrent(generation), out selectionState, out reconciled);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            if (!IsCurrent(generation) || captureRevision != entry.Revision)
            {
                return false;
            }

            AcceptedSelection = null;
            return true;
        }

        if (selection is null)
        {
            return false;
        }

        if (entry.TreeNavigationGeneration != treeGeneration)
        {
            _ = DeferTreeNavigation();
            return false;
        }

        CapturePending(selection, generation, selectionState, selectedNames, reconciled);
        return false;
    }

    /// <summary>Starts a wait if a tree request appeared during response capture.</summary>
    /// <returns>Whether a pending tree request was captured.</returns>
    private bool DeferTreeNavigation()
    {
        if (entry.PendingTreeNavigation() is not { } navigation)
        {
            return false;
        }

        _treeWait = new(navigation, _createTreeProbe(navigation.Target));
        return true;
    }

    /// <summary>Consumes the ordinary acceptance worker when its observations still match.</summary>
    /// <returns>The completed response, or null.</returns>
    private int? CompletePendingResponse()
    {
        var pending = _pending;
        if (pending is null)
        {
            return null;
        }

        var revision = _revision;
        var state = _capturedState;
        var names = _capturedNames;
        var matches = RevisionMatches(revision) && state == entry.CaptureState() &&
            ReplaySelectionMatches(names, getSelectedNames(), state.Folder) && state == entry.CaptureState() && RevisionMatches(revision);
        if (!ReferenceEquals(pending, _pending))
        {
            return null;
        }

        if (!matches)
        {
            pending.Dispose();
            _pending = null;
            _treeReplay = null;
            _capturedEntryIntent = null;
            return null;
        }

        return pending.TryTake(out var acceptedNames)
            ? FinishValidatedResponse(pending, acceptedNames, state.Folder)
            : null;
    }

    /// <summary>Completes a validated activation or affirmative response.</summary>
    /// <param name="pending">The worker whose result is being consumed.</param>
    /// <param name="acceptedNames">The validated selection.</param>
    /// <param name="currentFolder">The folder used to resolve the selection.</param>
    /// <returns>The completed affirmative response, or null after navigation.</returns>
    private int? FinishValidatedResponse(GtkFolderAcceptanceProbe pending, string[] acceptedNames, string? currentFolder)
    {
        var navigate = _entryActivation && _capturedEntryIntent is not null && acceptedNames.Length == 1 &&
            !FolderDialogNameSyntax.SameUnixFolder(acceptedNames[0], currentFolder);
        var generation = _responseGeneration;
        pending.Dispose();
        _pending = null;
        _treeReplay = null;
        _capturedEntryIntent = null;
        if (navigate)
        {
            return NavigateToValidatedFolder(acceptedNames[0], generation);
        }

        AcceptedSelection = acceptedNames.Length == 0 ? null : acceptedNames;
        return FolderAccept;
    }

    /// <summary>Starts GTK navigation only while the activating response still owns the session.</summary>
    /// <param name="folder">The validated destination.</param>
    /// <param name="generation">The activating response generation.</param>
    /// <returns>Null after navigation, or an invalid response when GTK rejects the request.</returns>
    private int? NavigateToValidatedFolder(string folder, long generation)
    {
        if (!IsCurrent(generation))
        {
            return null;
        }

        entry.BeginTreeNavigation(folder);
        var navigation = entry.TreeNavigationGeneration;
        if (!IsCurrent(generation))
        {
            entry.CancelTreeNavigation(navigation);
            return null;
        }

        if (entry.RequestFolderNavigation(folder))
        {
            return null;
        }

        entry.CancelTreeNavigation(navigation);
        if (!IsCurrent(generation))
        {
            return null;
        }

        AcceptedSelection = null;
        return FolderAccept;
    }

    /// <summary>Publishes a worker only if the response remains current across chooser reads.</summary>
    /// <param name="selection">The captured selection resolver.</param>
    /// <param name="generation">The response generation being captured.</param>
    /// <param name="selectionState">The native state used to construct the resolver.</param>
    /// <param name="selectedNames">The native selection used to construct the resolver.</param>
    /// <param name="reconciled">Whether navigation cleared a stale selection.</param>
    private void CapturePending(
        Func<Func<bool>, List<string>> selection,
        long generation,
        (string? Folder, string? Text) selectionState,
        string[] selectedNames,
        bool reconciled)
    {
        var revision = entry.Revision;
        var state = entry.CaptureState();
        if (!IsCurrent(generation) || !RevisionMatches(revision) || state != selectionState)
        {
            return;
        }

        var observed = getSelectedNames();
        var names = observed.ToArray();
        if (!IsCurrent(generation) || !RevisionMatches(revision) ||
            !CaptureSelectionMatches(names, selectedNames, observed, state.Folder, reconciled) ||
            state != entry.CaptureState() || !IsCurrent(generation) || !RevisionMatches(revision))
        {
            return;
        }

        _revision = revision;
        _capturedState = state;
        _capturedNames = names;
        _capturedEntryIntent = entry.CaptureEntryIntent();
        _pending = new(selection, dereferenceLinks);
    }

    /// <summary>Checks whether a capture still belongs to the latest live response.</summary>
    /// <param name="generation">The response generation being captured.</param>
    /// <returns>Whether the session remains active for that response.</returns>
    private bool IsCurrent(long generation) => !_disposed && _responseGeneration == generation;

    /// <summary>Allows harmless native notifications during a validated tree replay.</summary>
    /// <param name="revision">The captured general entry revision.</param>
    /// <returns>Whether the original response still owns the observed state.</returns>
    private bool RevisionMatches(long revision) => revision == entry.Revision ||
        (_capturedEntryIntent is { } intent && entry.CaptureEntryIntent() == intent) ||
        (_treeReplay is { } replay && entry.TreeNavigationIsCurrent(replay.Generation, replay.Edit, replay.Selection) && entry.TreeNavigationCommitted());

    /// <summary>Accepts equivalent empty and current-folder GTK selection notifications during a tree replay.</summary>
    /// <param name="captured">The captured native selection.</param>
    /// <param name="current">The current native selection.</param>
    /// <param name="folder">The captured current folder.</param>
    /// <returns>Whether both selections are compatible.</returns>
    private bool ReplaySelectionMatches(string[] captured, List<string> current, string? folder) =>
        captured.SequenceEqual(current, StringComparer.Ordinal) ||
        (_capturedEntryIntent is not null && IsFolderPlaceholder(captured, folder) && IsFolderPlaceholder(current, folder)) ||
        (_treeReplay is not null && IsTreeFolderSelection(captured, folder) && IsTreeFolderSelection(current, folder));

    /// <summary>Checks ordinary and tree-replay selection compatibility during capture.</summary>
    /// <param name="names">The newly observed selection.</param>
    /// <param name="selectedNames">The selection used to construct the resolver.</param>
    /// <param name="observed">The newly observed list.</param>
    /// <param name="folder">The current chooser folder.</param>
    /// <param name="reconciled">Whether navigation reconciled an older selection.</param>
    /// <returns>Whether the two observations are compatible.</returns>
    private bool CaptureSelectionMatches(string[] names, string[] selectedNames, List<string> observed, string? folder, bool reconciled) =>
        SelectionMatches(names, selectedNames, folder, reconciled) || ReplaySelectionMatches(selectedNames, observed, folder);

    /// <summary>Recognizes empty, current-folder, or known stale selections during a tree replay.</summary>
    /// <param name="names">The observed selection.</param>
    /// <param name="folder">The current chooser folder.</param>
    /// <returns>Whether the selection represents the navigated folder.</returns>
    private bool IsTreeFolderSelection(IReadOnlyList<string> names, string? folder) =>
        IsFolderPlaceholder(names, folder) || entry.IsStaleTreeSelection([.. names], folder);

    /// <summary>Reads a selection without using a result invalidated by a synchronous entry callback.</summary>
    /// <param name="generation">The response generation being captured.</param>
    /// <param name="observedRevision">The revision observed immediately before the latest read.</param>
    /// <returns>The stable selection, or null when superseded or continuously changing.</returns>
    private List<string>? ReadStableSelection(long generation, out long observedRevision)
    {
        observedRevision = entry.Revision;
        for (var attempt = 0; attempt < SelectionReadAttempts && IsCurrent(generation); attempt++)
        {
            observedRevision = entry.Revision;
            var selected = getSelectedNames();
            if (IsCurrent(generation) && RevisionMatches(observedRevision))
            {
                return selected;
            }
        }

        return null;
    }

    /// <summary>Removes and cancels the current worker, if present.</summary>
    private void CancelPending()
    {
        var pending = _pending;
        _pending = null;
        pending?.Dispose();
        _treeReplay = null;
        _capturedEntryIntent = null;
        var treeWait = _treeWait;
        _treeWait = null;
        treeWait?.Dispose();
    }

    /// <summary>Waits for a confirmed tree navigation without accepting the previous folder.</summary>
    /// <param name="wait">The pending tree request.</param>
    /// <returns>A completed invalid response or null while waiting.</returns>
    private int? CompleteTreeNavigation(TreeNavigationWait wait)
    {
        if (!entry.TreeNavigationIsCurrent(wait.Generation, wait.Edit, wait.Selection))
        {
            CancelPending();
            return null;
        }

        if (!wait.Validated)
        {
            return CompleteTreeValidation(wait);
        }

        if (!entry.TreeNavigationCommitted())
        {
            if (Stopwatch.GetElapsedTime(wait.Started, _getTimestamp()) >= TreeNavigationTimeout)
            {
                _ = RetireTreeWait(wait);
            }

            return null;
        }

        var replay = (wait.Generation, wait.Edit, wait.Selection);
        var response = _entryActivation ? FolderEntryActivate : FolderAccept;
        CancelPending();
        if (FilterResponse(response))
        {
            return FolderAccept;
        }

        if (_pending is null || !entry.TreeNavigationIsCurrent(replay.Generation, replay.Edit, replay.Selection))
        {
            return null;
        }

        _treeReplay = replay;
        return null;
    }

    /// <summary>Consumes the filesystem validation of the selected tree target.</summary>
    /// <param name="wait">The pending tree request.</param>
    /// <returns>A completed invalid response or null.</returns>
    private int? CompleteTreeValidation(TreeNavigationWait wait)
    {
        if (!wait.Probe.TryTake(out var paths))
        {
            return null;
        }

        if (paths.Length == 0)
        {
            if (!RetireTreeWait(wait))
            {
                return null;
            }

            AcceptedSelection = null;
            return FolderAccept;
        }

        wait.Started = _getTimestamp();
        wait.Validated = true;
        return CompleteTreeNavigation(wait);
    }

    /// <summary>Retires a wait only if resynchronization did not start a newer response.</summary>
    /// <param name="wait">The request being retired.</param>
    /// <returns>Whether the original response still owns completion.</returns>
    private bool RetireTreeWait(TreeNavigationWait wait)
    {
        var generation = _responseGeneration;
        entry.CancelTreeNavigation(wait.Generation);
        if (!ReferenceEquals(_treeWait, wait) || !IsCurrent(generation))
        {
            return false;
        }

        CancelPending();
        return true;
    }

    /// <summary>Tracks validation and identity of a deferred tree request.</summary>
    private sealed class TreeNavigationWait : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TreeNavigationWait"/> class.</summary>
        /// <param name="navigation">The captured tree request.</param>
        /// <param name="probe">The tree-target validator.</param>
        internal TreeNavigationWait((string Target, long Generation, long Edit, long Selection) navigation, GtkFolderAcceptanceProbe probe)
        {
            Generation = navigation.Generation;
            Edit = navigation.Edit;
            Selection = navigation.Selection;
            Probe = probe;
        }

        /// <summary>Gets the navigation generation.</summary>
        internal long Generation { get; }

        /// <summary>Gets the captured edit revision.</summary>
        internal long Edit { get; }

        /// <summary>Gets the captured selection revision.</summary>
        internal long Selection { get; }

        /// <summary>Gets or sets the monotonic start after filesystem validation completes.</summary>
        internal long Started { get; set; }

        /// <summary>Gets the target validator.</summary>
        internal GtkFolderAcceptanceProbe Probe { get; }

        /// <summary>Gets or sets whether the target exists.</summary>
        internal bool Validated { get; set; }

        /// <inheritdoc />
        public void Dispose() => Probe.Dispose();
    }
}
