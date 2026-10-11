// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Bounds work by source and isolates one unsupported scene from other viewport sources.</summary>
internal sealed partial class SoftwareViewportActor
{
    /// <summary>Completes scene cleanup while preserving a prior native failure.</summary>
    /// <param name="session">The session.</param>
    /// <param name="primaryError">The failure whose identity must remain the published result.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1429",
        Justification = "Retirement diagnostics are optional. A custom Exception.Data accessor failure must not replace the original operation failure.")]
    private static void TryCloseScene(SoftwareViewportSession session, Exception primaryError)
    {
        try
        {
            session.Scene?.Close();
            session.Scene = null;
        }
        catch (Exception cleanupError)
        {
            try
            {
                primaryError.Data["ViewportRetirementError"] ??= cleanupError;
            }
            catch (Exception)
            {
                // Optional diagnostic metadata must never replace the original operation failure.
            }
        }
    }

    /// <summary>Polls one immutable native submission and retains its actual failure identity.</summary>
    /// <param name="session">The live weak source session.</param>
    private static void ProcessFrame(SoftwareViewportSession session)
    {
        var scene = session.Scene;
        if (scene?.PreparedWork is not { } submission)
        {
            return;
        }

        ulong frame = 0;
        try
        {
            scene.Submit();
            frame = scene.PendingFrame;
            if (scene.PollFrame() is not { Lease: { } lease, Snapshot: { } submitted } completed)
            {
                return;
            }

            session.Publish(lease, submitted, completed.Epoch, completed.Generation);
        }
        catch (Exception error)
        {
            TryCloseScene(session, error);
            session.Fail(error, in submission, true, frame);
        }
    }

    /// <summary>Processes one coalesced source request without accessing its visual tree.</summary>
    /// <param name="session">The session.</param>
    private void Process(SoftwareViewportSession session)
    {
        if (_retiringContext)
        {
            return;
        }

        var work = session.TakeWork(session.Scene?.PendingSnapshot);
        try
        {
            ApplyWork(session, in work);
            ProcessFrame(session);
        }
        catch (Exception error)
        {
            TryCloseScene(session, error);
            session.Fail(error, in work);
        }

        lock (_gate)
        {
            if (session.CanRemove && session.Scene?.IsActive != true)
            {
                _ = _sessions.Remove(session);
            }
        }
    }

    /// <summary>Applies one request before native submission is polled without accessing the source.</summary>
    /// <param name="session">The weak source session.</param>
    /// <param name="work">The retirement flag, immutable snapshot, and request fence.</param>
    private void ApplyWork(SoftwareViewportSession session, in SoftwareViewportSession.Work work)
    {
        if (work.Retire)
        {
            session.Scene?.Close();
            session.Scene = null;
        }

        if (work.Snapshot is not { } snapshot)
        {
            return;
        }

        EnsureContext();
        session.Scene ??= new(this, _api!, _context, _resources!);
        session.Scene.Prepare(snapshot, work.Epoch, work.Generation);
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
        SoftwareViewportSession[] sessions;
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
