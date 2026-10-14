// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Bounds work by source and isolates one unsupported scene from other viewport sources.</summary>
internal sealed partial class RustViewportActor
{
    /// <summary>Completes scene cleanup while preserving a prior native failure.</summary>
    /// <param name="session">The session.</param>
    /// <param name="primaryError">The failure whose identity must remain the published result.</param>
    private static void TryCloseScene(RustViewportSession session, Exception primaryError)
    {
        try
        {
            session.Scene?.Close();
            session.Scene = null;
        }
        catch (Exception cleanupError)
        {
            primaryError.Data["ViewportRetirementError"] ??= cleanupError;
        }
    }

    /// <summary>Processes one coalesced source request without accessing its visual tree.</summary>
    /// <param name="session">The session.</param>
    private void Process(RustViewportSession session)
    {
        if (_retiringContext)
        {
            return;
        }

        var work = session.TakeWork();
        try
        {
            ApplyWork(session, in work);
        }
        catch (Exception error)
        {
            TryCloseScene(session, error);
            session.Fail(error, work.Epoch);
        }

        lock (_gate)
        {
            if (session.CanRemove && session.Scene?.IsActive != true)
            {
                _ = _sessions.Remove(session);
            }
        }
    }

    /// <summary>Applies one request and polls its completion without accessing the source.</summary>
    /// <param name="session">The weak source session.</param>
    /// <param name="work">The retirement flag, immutable snapshot, and request fence.</param>
    private void ApplyWork(RustViewportSession session, in RustViewportSession.Work work)
    {
        if (work.Retire)
        {
            session.Scene?.Close();
            session.Scene = null;
        }

        if (work.Snapshot is { } snapshot)
        {
            EnsureContext();
            session.Scene ??= new(this, _api!, _context, _resources!);
            session.Scene.Prepare(snapshot, work.Epoch);
        }

        session.Scene?.Submit();
        if (session.Scene?.PollFrame() is not { Lease: { } lease } completed)
        {
            return;
        }

        session.Publish(lease, completed.Epoch);
    }

    /// <summary>Publishes the first device-wide failure to every active weak session.</summary>
    /// <param name="error">The error.</param>
    private void FailContext(Exception error)
    {
        if (_contextFailure is not null)
        {
            return;
        }

        _contextFailure = error;
        RustViewportSession[] sessions;
        lock (_gate)
        {
            sessions = [.. _sessions];
        }

        foreach (var session in sessions)
        {
            TryCloseScene(session, error);
            session.FailCurrent(error);
        }
    }
}
