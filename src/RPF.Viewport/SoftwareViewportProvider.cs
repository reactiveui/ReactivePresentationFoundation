// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Provides optional real native viewport frames without GPU waits on the UI thread.</summary>
/// <remarks>Construction and diagnostics create no native thread/device. Disposal starts asynchronous retirement; outstanding independent frames remain valid.</remarks>
public sealed class SoftwareViewportProvider : IViewportFrameProvider, IDisposable, IAsyncDisposable
{
    /// <summary>Stores sessions for the retained viewport.</summary>
    private readonly ConditionalWeakTable<ViewportSceneSource, SoftwareViewportSession> _sessions = new();

    /// <summary>Stores actor for the retained viewport.</summary>
    private readonly Lazy<SoftwareViewportActor> _actor;

    /// <summary>Stores disposed for the retained viewport.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="SoftwareViewportProvider"/> class.</summary>
    public SoftwareViewportProvider()
        : this(static () => new Software.SoftwareViewportApi())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SoftwareViewportProvider"/> class.</summary>
    /// <param name="factory">The lazy native API factory.</param>
    internal SoftwareViewportProvider(Func<INativeViewportApi> factory) => _actor = new(() => new(factory));

    /// <summary>Gets the active provider-owned native actor count without starting it.</summary>
    public int ActiveNativeClientThreads => _actor.IsValueCreated ? _actor.Value.ActiveThreads : 0;

    /// <summary>Gets actual native capabilities/counters without eagerly loading a library.</summary>
    public SoftwareViewportStatistics Statistics => _actor.IsValueCreated ? _actor.Value.Statistics : new(0, 0, 0, 0, 0, 0, 0);

    /// <inheritdoc/>
    public IViewportFrameLease? AcquireFrame(ViewportSceneSource source, double dpiScaleX, double dpiScaleY)
    {
        ArgumentNullException.ThrowIfNull(source);
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        var snapshot = source.Prepare(dpiScaleX, dpiScaleY);
        if (snapshot is null)
        {
            if (_sessions.TryGetValue(source, out var previous))
            {
                previous.Retire();
            }

            return null;
        }

        if (!_sessions.TryGetValue(source, out var session))
        {
            session = _sessions.GetValue(source, CreateSession);
        }

        try
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
            return session.Request(snapshot);
        }
        catch (Exception)
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                session.Detach();
            }

            throw;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        foreach (var pair in _sessions)
        {
            pair.Value.Detach();
        }

        if (!_actor.IsValueCreated)
        {
            return;
        }

        _actor.Value.Dispose();
    }

    /// <summary>Detaches owner callbacks and awaits native actor retirement without invalidating independently held pixels.</summary>
    /// <returns>Completion when context and frame ownership drain; independently held leases can keep this pending.</returns>
    public ValueTask DisposeAsync()
    {
        Dispose();
        return _actor.IsValueCreated ? _actor.Value.DisposeAsync() : ValueTask.CompletedTask;
    }

    /// <summary>Captures weak source ownership and its verified UI dispatcher.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The operation result.</returns>
    private SoftwareViewportSession CreateSession(ViewportSceneSource source) => new(_actor.Value, source, Dispatcher.CurrentDispatcher);
}
