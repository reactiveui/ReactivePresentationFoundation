// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Publishes revision-fenced results and schedules weak UI invalidation.</summary>
internal sealed partial class RustViewportSession
{
    /// <summary>Publishes a completed frame only if its request is still current.</summary>
    /// <param name="lease">The lease.</param>
    /// <param name="epoch">The epoch.</param>
    internal void Publish(NativeViewportFrameLease lease, long epoch)
    {
        NativeViewportFrameLease? old;
        lock (_gate)
        {
            if (epoch != _epoch || _lastRequested is null || _retire)
            {
                lease.Dispose();
                return;
            }

            old = _current;
            _current = lease;
        }

        old?.Dispose();
        Notify();
    }

    /// <summary>Stores an asynchronous failure for the next owner-thread acquire.</summary>
    /// <param name="error">The error.</param>
    /// <param name="epoch">The epoch.</param>
    internal void Fail(Exception error, long epoch)
    {
        lock (_gate)
        {
            if (epoch != _epoch || _lastRequested is null)
            {
                return;
            }

            _failure = ExceptionDispatchInfo.Capture(error);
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
        }

        Notify();
    }

    /// <summary>Invalidates a surviving source on its cached owner dispatcher.</summary>
    /// <param name="weak">The weak.</param>
    private static void Deliver(WeakReference<RustViewportSession> weak)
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

        var weak = new WeakReference<RustViewportSession>(this);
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
