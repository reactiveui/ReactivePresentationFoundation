// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust.Tests;

/// <summary>Lets the owner enqueue a newer request before each native readback result.</summary>
internal sealed class ControlledReadback : IDisposable
{
    /// <summary>Defines the number of native polls before a completion is permitted.</summary>
    private const int DefaultCompletionInterval = 3;

    /// <summary>Stores the number of readback polls per permitted completion.</summary>
    private readonly int _completionInterval;

    /// <summary>Signals that the actor has entered the controlled native readback.</summary>
    private readonly SemaphoreSlim _entered = new(0);

    /// <summary>Allows the actor to return from one controlled native readback.</summary>
    private readonly SemaphoreSlim _allowed = new(0);

    /// <summary>Counts actor-owned readback turns.</summary>
    private int _turn;

    /// <summary>Stores the native frame currently held inside the controlled readback.</summary>
    private ulong _frame;

    /// <summary>Stops future native readback waits during cleanup.</summary>
    private int _stopped;

    /// <summary>Initializes a new instance of the <see cref="ControlledReadback"/> class.</summary>
    /// <param name="completionInterval">The number of controlled polls per completion.</param>
    internal ControlledReadback(int completionInterval = DefaultCompletionInterval) => _completionInterval = completionInterval;

    /// <summary>Gets the actual native frame currently waiting for the owner.</summary>
    internal ulong Frame => Volatile.Read(ref _frame);

    /// <inheritdoc/>
    public void Dispose()
    {
        _entered.Dispose();
        _allowed.Dispose();
    }

    /// <summary>Waits until the native actor is inside one readback call.</summary>
    internal void WaitUntilEntered() => TestViewport.WaitUntil(() => _entered.Wait(0));

    /// <summary>Allows exactly one readback return after the next owner request is queued.</summary>
    internal void Continue() => _ = _allowed.Release();

    /// <summary>Completes every third native poll after the owner has queued a newer request.</summary>
    /// <param name="frame">The actual submitted native frame identity.</param>
    /// <returns>Whether this native poll completes its frame.</returns>
    internal bool IsReady(ulong frame)
    {
        Volatile.Write(ref _frame, frame);
        if (Volatile.Read(ref _stopped) != 0)
        {
            return true;
        }

        _ = _entered.Release();
        if (!_allowed.Wait(TestViewport.TimeoutMilliseconds))
        {
            throw new TimeoutException("The owner did not release the controlled viewport readback.");
        }

        _turn++;
        return _turn % _completionInterval == 0;
    }

    /// <summary>Releases pending and future waits before asynchronous provider retirement.</summary>
    internal void Stop()
    {
        Volatile.Write(ref _stopped, 1);
        _ = _allowed.Release();
    }
}
