// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Publishes revision-fenced results and schedules weak UI invalidation.</summary>
internal sealed partial class SoftwareViewportSession
{
    /// <summary>Publishes forward progress from the same live target despite newer scene or camera requests.</summary>
    /// <param name="lease">The lease.</param>
    /// <param name="snapshot">The immutable snapshot that actually produced these pixels.</param>
    /// <param name="epoch">The submitted request sequence.</param>
    /// <param name="generation">The submitted lifetime generation.</param>
    internal void Publish(NativeViewportFrameLease lease, ViewportSceneSnapshot snapshot, long epoch, long generation)
    {
        NativeViewportFrameLease? old;
        lock (_gate)
        {
            if (!CanPublish(snapshot, epoch, generation))
            {
                lease.Dispose();
                return;
            }

            old = _current;
            _current = lease;
            _publishedEpoch = epoch;
            if (_recoverableFailureEpoch is { } failedEpoch && epoch > failedEpoch)
            {
                _failure = null;
                _recoverableFailureEpoch = null;
            }
        }

        old?.Dispose();
        Notify();
    }

    /// <summary>Stores a causally identified failure for the matching live source target.</summary>
    /// <param name="error">The original operation failure.</param>
    /// <param name="submission">The actual failed prepared or submitted request.</param>
    /// <param name="allowCompatible">Whether newer compatible requests may observe and recover this native failure.</param>
    /// <param name="frame">The actual native frame identity, or zero before submission succeeds.</param>
    internal void Fail(Exception error, in Work submission, bool allowCompatible = false, ulong frame = 0)
    {
        StampFailure(error, in submission, frame);
        lock (_gate)
        {
            if (_lastRequested is not { } requested || submission.Snapshot is not { } failed
                || submission.Generation != _generation || _retire || _detached
                || !IsSameTarget(failed, requested) || (!allowCompatible && submission.Epoch != _epoch))
            {
                return;
            }

            _failure = ExceptionDispatchInfo.Capture(error);
            _recoverableFailureEpoch = allowCompatible ? submission.Epoch : null;
        }

        Notify();
    }

    /// <summary>Publishes a device-wide failure without discarding independent acquired pixels.</summary>
    /// <param name="error">The error.</param>
    internal void FailCurrent(Exception error)
    {
        lock (_gate)
        {
            if (_lastRequested is null)
            {
                return;
            }

            _failure ??= ExceptionDispatchInfo.Capture(error);
            _recoverableFailureEpoch = null;
        }

        Notify();
    }

    /// <summary>Preserves actual submission diagnostics without retaining its scene resources or replacing its error.</summary>
    /// <param name="error">The original failure whose identity is preserved.</param>
    /// <param name="submission">The actual failed request.</param>
    /// <param name="frame">The actual submitted native frame identity.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1429",
        Justification = "Submission diagnostics are optional. Even a custom Exception.Data accessor failure must not replace the original native failure.")]
    private static void StampFailure(Exception error, in Work submission, ulong frame)
    {
        if (submission.Snapshot is not { } snapshot)
        {
            return;
        }

        try
        {
            error.Data[typeof(FailureIdentity)] = new FailureIdentity(snapshot.SourceId, snapshot.TargetRevision, submission.Epoch, submission.Generation, frame);
        }
        catch (Exception)
        {
            // Optional diagnostic metadata must never replace the original native failure.
        }
    }

    /// <summary>Invalidates a surviving source on its cached owner dispatcher.</summary>
    /// <param name="weak">The weak.</param>
    private static void Deliver(WeakReference<SoftwareViewportSession> weak)
    {
        if (!weak.TryGetTarget(out var session))
        {
            return;
        }

        lock (session._gate)
        {
            session._notificationQueued = false;
            if (session._lastRequested is null)
            {
                return;
            }
        }

        if (!session._source.TryGetTarget(out var source))
        {
            return;
        }

        source.NotifyFrameAvailable();
    }

    /// <summary>Checks publication fences while the session gate is held.</summary>
    /// <param name="snapshot">The immutable submitted snapshot.</param>
    /// <param name="epoch">The submitted request sequence.</param>
    /// <param name="generation">The submitted lifetime generation.</param>
    /// <returns>Whether the completion advances the same live source target.</returns>
    private bool CanPublish(ViewportSceneSnapshot snapshot, long epoch, long generation) =>
        generation == _generation && epoch > _publishedEpoch && _lastRequested is { } requested
        && !_retire && !_detached && !_dispatcher.HasShutdownStarted && _source.TryGetTarget(out _)
        && IsSameTarget(snapshot, requested);

    /// <summary>Coalesces a weak notification onto the cached source-owner dispatcher.</summary>
    private void Notify()
    {
        lock (_gate)
        {
            if (_notificationQueued || _dispatcher.HasShutdownStarted)
            {
                return;
            }

            _notificationQueued = true;
        }

        var weak = new WeakReference<SoftwareViewportSession>(this);
        try
        {
            _ = _dispatcher.BeginInvoke(() => Deliver(weak));
        }
        catch (InvalidOperationException)
        {
            lock (_gate)
            {
                _notificationQueued = false;
            }
        }
    }
}
