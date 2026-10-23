// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Engine;

/// <summary>Queueing of opens and commands.</summary>
internal static partial class MediaEngine
{
    /// <summary>Queues an open, which replaces queued work and invalidates the old source's records.</summary>
    /// <param name="session">The session.</param>
    /// <param name="request">The validated request.</param>
    /// <param name="source">The path.</param>
    /// <returns>The status.</returns>
    private static uint SubmitOpen(MediaSession session, NativeOpen request, string source)
    {
        lock (session.QueueLock)
        {
            if (request.SourceGeneration <= session.Generation.Read())
            {
                return NativeMethods.Stale;
            }

            var epoch = session.Epoch.Advance() + 1;
            session.Generation.Write(request.SourceGeneration);

            // Open replaces queued work from the old source; its lifecycle records are invalidated.
            session.Commands.Clear();
            session.LastSerial = 0;
            ResetForOpen(session, request);
            session.Commands.Add(new(
                new(source, request.SourceGeneration, epoch, request.DesiredState, request.Scrubbing != 0, request.Rate, request.Volume, request.Balance, request.Muted != 0),
                default,
                epoch));
            Monitor.PulseAll(session.QueueLock);
            return NativeMethods.Ok;
        }
    }

    /// <summary>Queues a command after checking it against the session state.</summary>
    /// <param name="session">The session.</param>
    /// <param name="request">The validated command.</param>
    /// <returns>The status.</returns>
    private static uint SubmitCommand(MediaSession session, NativeCommand request)
    {
        lock (session.QueueLock)
        {
            if (!session.IsValid(request.SourceGeneration) || request.Serial <= session.LastSerial)
            {
                return NativeMethods.Stale;
            }

            NativeState state;
            lock (session.SharedLock)
            {
                state = session.State;
            }

            var rejected = Reject(session, request, state);
            if (rejected != NativeMethods.Ok)
            {
                return rejected;
            }

            var epoch = Interrupts(request, state) ? session.Epoch.Advance() + 1 : session.Epoch.Value;
            if (request.Kind == MediaWorker.CloseCommand)
            {
                ResetForClose(session, request);
            }

            session.LastSerial = request.Serial;
            session.Commands.Add(new(null, request, epoch));
            Monitor.PulseAll(session.QueueLock);
            return NativeMethods.Ok;
        }
    }

    /// <summary>Gives the shared state the shape of a source that is opening.</summary>
    /// <param name="session">The session.</param>
    /// <param name="request">The open request.</param>
    private static void ResetForOpen(MediaSession session, NativeOpen request)
    {
        lock (session.SharedLock)
        {
            session.ResetShared();
            var state = MediaSession.NewState();
            state.SourceGeneration = request.SourceGeneration;
            state.ActualState = NativeProtocol.StateOpening;
            state.DesiredState = request.DesiredState;
            session.State = state;
        }
    }

    /// <summary>Drops queued work and resets the shared state for a close command.</summary>
    /// <param name="session">The session.</param>
    /// <param name="request">The close command.</param>
    private static void ResetForClose(MediaSession session, NativeCommand request)
    {
        session.Commands.Clear();
        lock (session.SharedLock)
        {
            session.ResetShared();
            var reset = MediaSession.NewState();
            reset.SourceGeneration = request.SourceGeneration;
            reset.AcceptedSerial = request.Serial;
            session.State = reset;
        }
    }

    /// <summary>Decides whether a command must interrupt the work in flight.</summary>
    /// <param name="request">The command.</param>
    /// <param name="state">The state snapshot.</param>
    /// <returns>Whether blocking source work should be cancelled.</returns>
    private static bool Interrupts(NativeCommand request, NativeState state)
    {
        if (request.Kind == MediaWorker.CloseCommand)
        {
            return true;
        }

        return state.ActualState != NativeProtocol.StateOpening
            && (IsPositional(request) || (request.Kind == NativeProtocol.CommandPlay && state.ActualState == NativeProtocol.StateEnded));
    }

    /// <summary>Checks whether a command moves the playback position or rate.</summary>
    /// <param name="request">The command.</param>
    /// <returns>Whether it is a seek, stop or rate change.</returns>
    private static bool IsPositional(NativeCommand request) => request.Kind is NativeProtocol.CommandSeek or NativeProtocol.CommandStop or NativeProtocol.CommandRate;

    /// <summary>Applies the state rules that refuse a command.</summary>
    /// <param name="session">The session.</param>
    /// <param name="request">The command.</param>
    /// <param name="state">The state snapshot.</param>
    /// <returns>Ok, or the status that refuses the command.</returns>
    private static uint Reject(MediaSession session, NativeCommand request, NativeState state)
    {
        var isClose = request.Kind == MediaWorker.CloseCommand;
        if (state.ActualState == NativeProtocol.StateFailed && !isClose)
        {
            return NativeMethods.Failure;
        }

        if (IsPositional(request) && CannotMove(request, state))
        {
            return NativeMethods.Unsupported;
        }

        return session.Commands.Count == MediaSession.CommandCapacity && !isClose ? NativeMethods.Busy : NativeMethods.Ok;
    }

    /// <summary>Checks whether a positional command is refused because the source is still opening or cannot seek.</summary>
    /// <param name="request">The positional command.</param>
    /// <param name="state">The state snapshot.</param>
    /// <returns>Whether the command is unsupported right now.</returns>
    private static bool CannotMove(NativeCommand request, NativeState state)
    {
        var opening = state.ActualState == NativeProtocol.StateOpening;
        var refusedWhileOpening = request.Kind is NativeProtocol.CommandSeek or NativeProtocol.CommandRate;
        var cannotSeek = (state.Flags & NativeProtocol.CanSeekFlag) == 0;
        return opening ? refusedWhileOpening : cannotSeek;
    }
}
