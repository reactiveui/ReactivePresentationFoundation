// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Correlates native target transitions independently of root document loading.</content>
public sealed partial class ServoBrowserBackend
{
    /// <summary>The native target commit notice.</summary>
    private const uint TargetCommittedNoticeKind = 8;

    /// <summary>The native target load completion notice.</summary>
    private const uint TargetCompletedNoticeKind = 9;

    /// <summary>The native target terminal notice.</summary>
    private const uint TargetTerminalNoticeKind = 10;

    /// <summary>The maximum number of outstanding target requests in one view.</summary>
    private const int MaximumTargetRequests = 256;

    /// <summary>Tracks independent target request generations and commits.</summary>
    private readonly Dictionary<ulong, TargetNavigationState> _targetRequests = [];

    /// <summary>The last allocated target request identifier.</summary>
    private ulong _targetRequestSequence;

    /// <summary>Distinguishes normal cancellation from an unavailable native destination.</summary>
    /// <param name="transition">The native terminal outcome.</param>
    private static void HandleTargetTerminal(TargetNavigationNotice transition)
    {
        if (transition.Outcome is "denied" or "aborted" or "closed" or "superseded")
        {
            return;
        }

        throw new NotSupportedException($"Native target navigation could not complete: {transition.Outcome}.");
    }

    /// <summary>Submits one native target request after frontend approval.</summary>
    /// <param name="request">The owned navigation payload.</param>
    private void NavigateTarget(RPF.Presentation.BrowserNavigationRequest request)
    {
        if (_targetRequests.Count >= MaximumTargetRequests || _targetRequestSequence == ulong.MaxValue)
        {
            throw new InvalidOperationException("The view has reached its target navigation request limit.");
        }

        var id = ++_targetRequestSequence;
        _session.LoadTarget(request, id);
        if (string.Equals(request.TargetFrameName, "_top", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(request.TargetFrameName, "_parent", StringComparison.OrdinalIgnoreCase))
        {
            BeginNavigationGeneration();
        }

        _targetRequests.Add(id, new(_navigationGeneration));
    }

    /// <summary>Dispatches genuine target transitions while preserving the root URI for subframes.</summary>
    /// <param name="notice">The correlated native transition.</param>
    private void DispatchTargetNotice((uint Kind, ulong Id, string Text) notice)
    {
        if (!_targetRequests.TryGetValue(notice.Id, out var state))
        {
            return;
        }

        if (state.Generation != _navigationGeneration)
        {
            _ = _targetRequests.Remove(notice.Id);
            return;
        }

        var transition = JsonSerializer.Deserialize(notice.Text, BrowserNavigationJsonContext.Default.TargetNavigationNotice)
            ?? throw new InvalidDataException("The native target transition is missing.");
        if (notice.Kind == TargetTerminalNoticeKind)
        {
            _ = _targetRequests.Remove(notice.Id);
            HandleTargetTerminal(transition);
            return;
        }

        if (string.IsNullOrEmpty(transition.ContextId) || !Uri.TryCreate(transition.FinalUri, UriKind.Absolute, out var uri))
        {
            throw new InvalidDataException("The native target transition has no context or absolute URI.");
        }

        if (notice.Kind == TargetCommittedNoticeKind)
        {
            DispatchTargetCommit(state, transition, uri);
            return;
        }

        if (!state.Committed)
        {
            throw new InvalidDataException("Native target completion preceded its commit.");
        }

        _ = _targetRequests.Remove(notice.Id);
        LoadCompleted?.Invoke(this, new(uri));
    }

    /// <summary>Publishes target activation without replacing the root URI for a child context.</summary>
    /// <param name="state">The tracked host request.</param>
    /// <param name="transition">The genuine native activation.</param>
    /// <param name="uri">The activated target's final URI.</param>
    private void DispatchTargetCommit(TargetNavigationState state, TargetNavigationNotice transition, Uri uri)
    {
        state.Committed = true;
        if (transition.IsRoot)
        {
            _source = uri;
        }

        Navigated?.Invoke(this, new(uri));
    }

    /// <summary>Tracks one request within its root document generation.</summary>
    /// <param name="generation">The root document generation at submission.</param>
    private sealed class TargetNavigationState(long generation)
    {
        /// <summary>Gets the root document generation at submission.</summary>
        internal long Generation { get; } = generation;

        /// <summary>Gets or sets whether native history activated the target document.</summary>
        internal bool Committed { get; set; }
    }
}
