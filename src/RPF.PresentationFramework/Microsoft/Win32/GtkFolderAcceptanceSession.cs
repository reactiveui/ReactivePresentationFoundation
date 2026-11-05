// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

/// <summary>Keeps a folder acceptance transaction attached to the active GTK modal frame.</summary>
/// <param name="dialog">The owner-thread native chooser.</param>
/// <param name="entry">The owner-thread folder entry.</param>
/// <param name="getSelectedNames">Reads native selection on the owner thread.</param>
/// <param name="dereferenceLinks">Whether to resolve selected directory links.</param>
internal sealed class GtkFolderAcceptanceSession(nint dialog, GtkFolderNameEntry entry, Func<List<string>> getSelectedNames, bool dereferenceLinks) : IDisposable
{
    /// <summary>The standard GTK affirmative response.</summary>
    private const int Accept = -3;

    /// <summary>The custom affirmative folder response.</summary>
    private const int FolderAccept = 1;

    /// <summary>Bounds retries when callbacks change the selection during its initial read.</summary>
    private const int SelectionReadAttempts = 3;

    /// <summary>The current cancellable acceptance operation.</summary>
    private GtkFolderAcceptanceProbe? _pending;

    /// <summary>Identifies the latest native response or disposal.</summary>
    private long _responseGeneration;

    /// <summary>Whether this session no longer accepts responses.</summary>
    private bool _disposed;

    /// <summary>The entry generation captured before validation.</summary>
    private long _revision;

    /// <summary>The raw native navigation and entry state.</summary>
    private (string? Folder, string? Text) _capturedState;

    /// <summary>The native selected paths captured before validation.</summary>
    private string[] _capturedNames = [];

    /// <summary>Gets the validated selection after completion, or null for invalid input.</summary>
    internal string[]? AcceptedSelection { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        _disposed = true;
        _responseGeneration++;
        CancelPending();
    }

    /// <summary>Defers affirmative responses while leaving cancellation connected.</summary>
    /// <param name="value">The native response identifier.</param>
    /// <returns>Whether the modal frame may finish immediately.</returns>
    internal bool FilterResponse(int value)
    {
        var generation = ++_responseGeneration;
        if (value is not (FolderAccept or Accept))
        {
            CancelPending();
            return true;
        }

        if (_disposed)
        {
            return false;
        }

        entry.ThrowIfFailed();
        CancelPending();
        Func<Func<bool>, List<string>>? selection;
        (string? Folder, string? Text) selectionState;
        string[] selectedNames;
        bool reconciled;
        var captureRevision = entry.Revision;
        try
        {
            var selected = ReadStableSelection(generation, out captureRevision);
            if (selected is null)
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

        CapturePending(selection, generation, selectionState, selectedNames, reconciled);
        return false;
    }

    /// <summary>Consumes validation only while the captured native state still matches.</summary>
    /// <returns>The affirmative response after validation, or null while still waiting.</returns>
    internal int? CompleteResponse()
    {
        var pending = _pending;
        if (pending is null)
        {
            return null;
        }

        var revision = _revision;
        var state = _capturedState;
        var names = _capturedNames;
        var matches = revision == entry.Revision && state == entry.CaptureState() &&
            names.SequenceEqual(getSelectedNames(), StringComparer.Ordinal) && state == entry.CaptureState() && revision == entry.Revision;
        if (!ReferenceEquals(pending, _pending))
        {
            return null;
        }

        if (!matches)
        {
            pending.Dispose();
            _pending = null;
            return null;
        }

        if (!pending.TryTake(out var acceptedNames))
        {
            return null;
        }

        pending.Dispose();
        _pending = null;
        AcceptedSelection = acceptedNames.Length == 0 ? null : acceptedNames;
        return FolderAccept;
    }

    /// <summary>Checks whether the final selection still matches the resolver's input.</summary>
    /// <param name="names">The final native selection.</param>
    /// <param name="selectedNames">The resolver's native selection.</param>
    /// <param name="folder">The captured folder.</param>
    /// <param name="reconciled">Whether navigation cleared an older selection.</param>
    /// <returns>Whether the observations are compatible.</returns>
    private static bool SelectionMatches(string[] names, string[] selectedNames, string? folder, bool reconciled) =>
        names.SequenceEqual(selectedNames, StringComparer.Ordinal) ||
        (reconciled && (names.Length == 0 || (names.Length == 1 && string.Equals(names[0], folder, StringComparison.Ordinal))));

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
        if (!IsCurrent(generation) || revision != entry.Revision || state != selectionState)
        {
            return;
        }

        var names = getSelectedNames().ToArray();
        if (!IsCurrent(generation) || revision != entry.Revision || !SelectionMatches(names, selectedNames, state.Folder, reconciled) ||
            state != entry.CaptureState() || !IsCurrent(generation) || revision != entry.Revision)
        {
            return;
        }

        _revision = revision;
        _capturedState = state;
        _capturedNames = names;
        _pending = new(selection, dereferenceLinks);
    }

    /// <summary>Checks whether a capture still belongs to the latest live response.</summary>
    /// <param name="generation">The response generation being captured.</param>
    /// <returns>Whether the session remains active for that response.</returns>
    private bool IsCurrent(long generation) => !_disposed && _responseGeneration == generation;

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
            if (IsCurrent(generation) && observedRevision == entry.Revision)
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
    }
}
