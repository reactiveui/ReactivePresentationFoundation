// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if NET9_0_OR_GREATER
using ThreadLock = System.Threading.Lock;
#endif

namespace RPF.Viewport;

/// <summary>Multiplexes native GPU contexts/scenes on one lazy provider-owned OS thread.</summary>
/// <param name="factory">The factory.</param>
internal sealed partial class SoftwareViewportActor(Func<INativeViewportApi> factory) : IDisposable, IAsyncDisposable
{
    /// <summary>Defines maximum sources for the retained viewport.</summary>
    private const int MaximumSources = 32;

    /// <summary>Defines poll milliseconds for the retained viewport.</summary>
    private const int PollMilliseconds = 5;

#if NET9_0_OR_GREATER
    /// <summary>Stores gate for the retained viewport.</summary>
    private readonly ThreadLock _gate = new();
#else
    /// <summary>Stores gate for the retained viewport.</summary>
    private readonly object _gate = new();
#endif

    /// <summary>Stores wake for the retained viewport.</summary>
    private readonly AutoResetEvent _wake = new(false);

    /// <summary>Stores sessions for the retained viewport.</summary>
    private readonly List<SoftwareViewportSession> _sessions = [with(capacity: MaximumSources)];

    /// <summary>Stores turn for the retained viewport.</summary>
    private readonly SoftwareViewportSession?[] _turn = new SoftwareViewportSession?[MaximumSources];

    /// <summary>Stores releases for the retained viewport.</summary>
    private readonly ConcurrentQueue<NativeFrameRelease> _releases = new();

    /// <summary>Stores frames for the retained viewport.</summary>
    private readonly HashSet<ulong> _frames = [];

    /// <summary>Completes after requested shutdown drains native context/frame ownership and retires the actor loop.</summary>
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Stores thread for the retained viewport.</summary>
    private Thread? _thread;

    /// <summary>Stores api for the retained viewport.</summary>
    private INativeViewportApi? _api;

    /// <summary>Stores resources for the retained viewport.</summary>
    private NativeResourceCache? _resources;

    /// <summary>Stores context for the retained viewport.</summary>
    private ulong _context;

    /// <summary>Stores device generation for the retained viewport.</summary>
    private ulong _deviceGeneration;

    /// <summary>Stores context failure for the retained viewport.</summary>
    private Exception? _contextFailure;

    /// <summary>Stores stopping for the retained viewport.</summary>
    private bool _stopping;

    /// <summary>Stores retiring context for the retained viewport.</summary>
    private bool _retiringContext;

    /// <summary>Stores cursor for the retained viewport.</summary>
    private int _cursor;

    /// <summary>Stores statistics for the retained viewport.</summary>
    private SoftwareViewportStatistics _statistics = new(0, 0, 0, 0, 0, 0, 0);

    /// <summary>Gets the provider-owned OS thread count without starting a worker.</summary>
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

    /// <summary>Gets the current native capability/counter snapshot.</summary>
    internal SoftwareViewportStatistics Statistics => Volatile.Read(ref _statistics);

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_stopping)
            {
                return;
            }

            _stopping = true;
            foreach (var session in _sessions)
            {
                session.Retire();
            }
        }

        lock (_gate)
        {
            if (_thread is null)
            {
                _wake.Dispose();
                _ = _stopped.TrySetResult();
            }
        }

        Wake();
    }

    /// <summary>Starts nonblocking retirement and awaits native context/frame ownership drain.</summary>
    /// <returns>Completion after actual actor cleanup; callers may bound their own wait.</returns>
    public ValueTask DisposeAsync()
    {
        Dispose();
        return new(_stopped.Task);
    }

    /// <summary>Registers a coalesced source and lazily starts its single native owner thread.</summary>
    /// <param name="session">The session.</param>
    internal void Register(SoftwareViewportSession session)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            if (!_sessions.Contains(session))
            {
                if (_sessions.Count >= MaximumSources)
                {
                    throw new InvalidOperationException("The viewport provider's bounded source registry is full.");
                }

                _sessions.Add(session);
            }

            if (_thread is null)
            {
                _thread = new(Run) { IsBackground = true, Name = "RPF viewport GPU actor" };
                _thread.Start();
            }
        }

        Wake();
    }

    /// <summary>Wakes the actor without blocking on its native work.</summary>
    internal void Wake()
    {
        try
        {
            _ = _wake.Set();
        }
        catch (ObjectDisposedException)
        {
            // The final native frame has drained and asynchronous shutdown has already completed.
        }
    }

    /// <summary>Services fair coalesced source work and queued native releases on one OS thread.</summary>
    private void Run()
    {
        while (true)
        {
            int count;
            lock (_gate)
            {
                count = _sessions.Count;
                for (var index = 0; index < count; index++)
                {
                    _turn[index] = _sessions[index];
                }
            }

            DrainFrameReleases();
            for (var offset = 0; offset < count; offset++)
            {
                var index = (_cursor + offset) % count;
                var session = _turn[index]!;
                _turn[index] = null;
                Process(session);
            }

            _cursor = count == 0 ? 0 : (_cursor + 1) % count;
            PollNative();
            lock (_gate)
            {
                if (_sessions.Count == 0 && (_frames.Count == 0 || _stopping) && TryDestroyContext())
                {
                    _thread = null;
                    if (_stopping)
                    {
                        _wake.Dispose();
                        _ = _stopped.TrySetResult();
                    }

                    return;
                }
            }

            _ = _wake.WaitOne(PollMilliseconds);
        }
    }
}
