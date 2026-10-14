// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Dispatches native policy and document notifications outside engine callbacks.</content>
public sealed partial class ServoBrowserBackend
{
    /// <summary>The native request policy notice.</summary>
    private const uint PolicyNoticeKind = 1;

    /// <summary>The native committed document notice.</summary>
    private const uint CommittedNoticeKind = 2;

    /// <summary>The native completed load notice.</summary>
    private const uint CompletedNoticeKind = 3;

    /// <summary>The native document crash notice.</summary>
    private const uint CrashNoticeKind = 4;

    /// <summary>The committed implicit startup document notice.</summary>
    private const uint InitialCommittedNoticeKind = 5;

    /// <summary>The completed implicit startup document notice.</summary>
    private const uint InitialCompletedNoticeKind = 6;

    /// <summary>Retains undelivered notices when a frontend handler throws.</summary>
    private readonly Queue<(uint Kind, ulong Id, string Text)> _navigationNotices = new();

    /// <summary>Records the native commit for the current navigation generation.</summary>
    private bool _hasNativeCommit;

    /// <summary>Retains completion when native history publication arrives later.</summary>
    private bool _hasPendingNativeCompletion;

    /// <summary>Filters startup notices and propagates native document crashes.</summary>
    /// <param name="notice">The ordered native notice.</param>
    /// <returns>Whether the notice belongs to implicit startup.</returns>
    private static bool HandleLifecycleNotice((uint Kind, ulong Id, string Text) notice)
    {
        if (notice.Kind is InitialCommittedNoticeKind or InitialCompletedNoticeKind)
        {
            return true;
        }

        if (notice.Kind != CrashNoticeKind)
        {
            return false;
        }

        throw new InvalidOperationException($"Servo document crashed: {notice.Text}");
    }

    /// <summary>Starts an independent generation without retaining earlier document notifications.</summary>
    private void BeginNavigationGeneration()
    {
        ++_navigationGeneration;
        _hasNativeCommit = false;
        _hasPendingNativeCompletion = false;
    }

    /// <summary>Publishes each ordered engine event using its own URI snapshot.</summary>
    /// <param name="notices">The drained native notification batch.</param>
    /// <param name="frameChanged">Whether the rendered frame changed.</param>
    private void DispatchNativeNavigation(List<(uint Kind, ulong Id, string Text)> notices, bool frameChanged)
    {
        foreach (var notice in notices)
        {
            _navigationNotices.Enqueue(notice);
        }

        var batchGeneration = _navigationGeneration;
        _dispatching = true;
        try
        {
            while (!_disposed && _navigationNotices.TryDequeue(out var notice))
            {
                DispatchNativeNotice(notice, batchGeneration);
            }

            if (!_disposed && frameChanged)
            {
                FrameChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            _dispatching = false;
        }
    }

    /// <summary>Dispatches one policy or document notice.</summary>
    /// <param name="notice">The engine notice.</param>
    /// <param name="batchGeneration">The navigation generation when dispatch began.</param>
    private void DispatchNativeNotice((uint Kind, ulong Id, string Text) notice, long batchGeneration)
    {
        if (notice.Kind is >= TargetCommittedNoticeKind and <= TargetTerminalNoticeKind)
        {
            DispatchTargetNotice(notice);
            return;
        }

        if (HandleLifecycleNotice(notice))
        {
            return;
        }

        var uri = string.IsNullOrEmpty(notice.Text) ? null : new Uri(notice.Text, UriKind.Absolute);
        var missingUri = uri is null;
        var superseded = batchGeneration != _navigationGeneration;
        if (notice.Kind == PolicyNoticeKind)
        {
            SettleNativePolicy(notice.Id, uri, missingUri, superseded);
            return;
        }

        if (uri is null || superseded)
        {
            return;
        }

        if (notice.Kind == CommittedNoticeKind)
        {
            DispatchCommittedNavigation(uri, batchGeneration);
            return;
        }

        if (notice.Kind == CompletedNoticeKind)
        {
            DispatchCompletedNavigation(uri);
            return;
        }

        throw new InvalidDataException("Unknown native navigation notice kind.");
    }

    /// <summary>Publishes commit before any completion held for this generation.</summary>
    /// <param name="uri">The committed document URI.</param>
    /// <param name="generation">The generation before user handlers run.</param>
    private void DispatchCommittedNavigation(Uri uri, long generation)
    {
        _hasNativeCommit = true;
        _source = uri;
        var pendingCompletion = _hasPendingNativeCompletion;
        _hasPendingNativeCompletion = false;
        Navigated?.Invoke(this, new(uri));
        if (!pendingCompletion || _disposed || generation != _navigationGeneration)
        {
            return;
        }

        LoadCompleted?.Invoke(this, new(uri));
    }

    /// <summary>Retains an early completion until native history publishes its commit.</summary>
    /// <param name="uri">The completed document URI.</param>
    private void DispatchCompletedNavigation(Uri uri)
    {
        if (_hasNativeCommit)
        {
            LoadCompleted?.Invoke(this, new(uri));
            return;
        }

        _hasPendingNativeCompletion = true;
    }

    /// <summary>Settles a held request after frontend handlers have returned.</summary>
    /// <param name="id">The native request identifier.</param>
    /// <param name="uri">The proposed destination.</param>
    /// <param name="missingUri">Whether the engine omitted the proposed URI.</param>
    /// <param name="superseded">Whether a new frontend request superseded the drained batch.</param>
    private void SettleNativePolicy(ulong id, Uri? uri, bool missingUri, bool superseded)
    {
        if (missingUri || superseded)
        {
            _session.RespondToNavigation(id, false);
            return;
        }

        var args = new RPF.Presentation.BrowserNavigatingEventArgs(uri, System.Windows.Navigation.NavigationMode.New);
        var generation = _navigationGeneration;
        var allow = false;
        try
        {
            _navigating?.Invoke(this, args);
            allow = !args.Cancel && !_disposed && generation == _navigationGeneration;
            if (allow)
            {
                _hasNativeCommit = false;
                _hasPendingNativeCompletion = false;
            }
        }
        finally
        {
            if (!_disposed)
            {
                _session.RespondToNavigation(id, allow);
            }
        }
    }
}
