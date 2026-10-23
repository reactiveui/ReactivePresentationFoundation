// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Multiplexes native client affinity, with bounded fair work and no idle native thread.</summary>
internal sealed class FFmpegMediaActor : IAsyncDisposable
{
    /// <summary>The maximum bounded provider session registry.</summary>
    private const int MaximumSessions = 64;

    /// <summary>The idle polling wait in milliseconds.</summary>
    private const int PollWaitMilliseconds = 10;

    /// <summary>Serializes registration, actor identity, wake ownership and provider shutdown.</summary>
    private readonly MediaAdapterLock _gate = new();

    /// <summary>The bounded active session registry.</summary>
    private readonly List<FFmpegMediaSession> _sessions = [with(capacity: MaximumSessions)];

    /// <summary>The reusable fair-turn snapshot.</summary>
    private readonly FFmpegMediaSession?[] _turn = new FFmpegMediaSession?[MaximumSessions];

    /// <summary>The owned interruptible actor wait.</summary>
    [SuppressMessage(
        "Usage",
        "CA2213",
        Justification = "This wait handle is released under the ownership gate only after cancellation attempts complete and the actor session registry drains: " +
            "DisposeAsync releases an already idle actor; SnapshotTurn releases an active actor after its final session retires. " +
            "Early caller-side disposal would race the active actor wait and native-session cleanup.")]
    private readonly AutoResetEvent _wake = new(false);

    /// <summary>Completes when provider shutdown releases all managed native-client ownership.</summary>
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The current actor thread, or null between active source groups.</summary>
    private Thread? _thread;

    /// <summary>The next rotated start index.</summary>
    private int _cursor;

    /// <summary>Whether provider ownership has been relinquished.</summary>
    private bool _shutdown;

    /// <summary>Whether the wait handle has been disposed under the gate.</summary>
    private bool _wakeDisposed;

    /// <summary>The first cancellation or session-retirement failure retained until provider shutdown completes.</summary>
    private Exception? _retirementFailure;

    /// <summary>Whether the first shutdown invocation has attempted cancellation of every admitted session.</summary>
    private bool _cancellationComplete;

    /// <summary>Gets the current provider-owned client thread count, excluding Rust decoder/audio workers.</summary>
    internal int ActiveThreads
    {
        get
        {
            lock (_gate)
            {
                return _thread is null ? 0 : 1;
            }
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        FFmpegMediaSession[] sessions = [];
        var ownsCancellation = false;
        lock (_gate)
        {
            if (!_shutdown)
            {
                _shutdown = true;
                sessions = _sessions.ToArray();
                ownsCancellation = true;
            }
        }

        foreach (var session in sessions)
        {
            try
            {
                session.Cancel();
            }
            catch (Exception error)
            {
                ReportRetirementFailure(error);
            }
        }

        if (ownsCancellation)
        {
            lock (_gate)
            {
                _cancellationComplete = true;
                if (_thread is null)
                {
                    _wakeDisposed = true;
                    _wake.Dispose();
                    CompleteShutdown();
                }
            }
        }

        Wake();
        await _stopped.Task.ConfigureAwait(false);
    }

    /// <summary>Registers a session and lazily starts one provider-owned native client actor.</summary>
    /// <param name="session">The newly created session.</param>
    internal void Register(FFmpegMediaSession session)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_shutdown, this);
            if (_sessions.Count >= MaximumSessions)
            {
                throw new InvalidOperationException("The provider's bounded native-client session registry is full.");
            }

            _sessions.Add(session);
            if (_thread is null)
            {
                _thread = new(Run) { IsBackground = true, Name = "RPF media native actor" };
                try
                {
                    _thread.Start();
                }
                catch
                {
                    _thread = null;
                    _ = _sessions.Remove(session);
                    throw;
                }
            }
        }

        Wake();
    }

    /// <summary>Retains the first real cancellation or cleanup failure without preventing later owned sessions from draining.</summary>
    /// <param name="error">The actual failure reported by session retirement or provider cancellation.</param>
    internal void ReportRetirementFailure(Exception error)
    {
        lock (_gate)
        {
            _retirementFailure ??= error;
        }
    }

    /// <summary>Interrupts the short polling wait without racing wait-handle disposal.</summary>
    internal void Wake()
    {
        lock (_gate)
        {
            if (!_wakeDisposed)
            {
                _ = _wake.Set();
            }
        }
    }

    /// <summary>Completes shared shutdown only after ownership has drained, preserving the first retirement failure.</summary>
    private void CompleteShutdown()
    {
        if (_retirementFailure is { } error)
        {
            _ = _stopped.TrySetException(error);
        }
        else
        {
            _ = _stopped.TrySetResult();
        }
    }

    /// <summary>Runs bounded session turns and retires the native-client thread while idle.</summary>
    private void Run()
    {
        while (true)
        {
            var count = SnapshotTurn();
            if (count == 0)
            {
                return;
            }

            for (var offset = 0; offset < count; offset++)
            {
                var index = (_cursor + offset) % count;
                var session = _turn[index]!;
                _turn[index] = null;
                if (!session.PollTurn())
                {
                    lock (_gate)
                    {
                        _ = _sessions.Remove(session);
                    }
                }
            }

            _cursor = (_cursor + 1) % count;

            // Native probe/decode/audio run on Rust workers; UI handoff cannot block this actor.
            _ = _wake.WaitOne(PollWaitMilliseconds);
        }
    }

    /// <summary>Copies a bounded turn without nullable array conversion and retires shutdown ownership when empty.</summary>
    /// <returns>The number of sessions in this fair turn.</returns>
    private int SnapshotTurn()
    {
        lock (_gate)
        {
            var count = _sessions.Count;
            if (count == 0)
            {
                _thread = null;
                if (_shutdown && _cancellationComplete)
                {
                    _wakeDisposed = true;
                    _wake.Dispose();
                    CompleteShutdown();
                }

                return 0;
            }

            for (var index = 0; index < count; index++)
            {
                _turn[index] = _sessions[index];
            }

            return count;
        }
    }
}
