// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Runs one invocation on a foreign thread and keeps its outcome for the observing thread.</summary>
/// <typeparam name="T">The invocation result type.</typeparam>
internal sealed class ForeignInvocation<T>
{
    /// <summary>The foreign caller thread.</summary>
    private readonly Thread _thread;

    /// <summary>The value returned by the foreign invocation.</summary>
    private T? _value;

    /// <summary>The exception thrown by the foreign invocation.</summary>
    private Exception? _failure;

    /// <summary>Initializes a new instance of the <see cref="ForeignInvocation{T}"/> class.</summary>
    /// <param name="invoke">The invocation to run on the foreign thread.</param>
    internal ForeignInvocation(Func<T> invoke)
    {
        _thread = new(() =>
        {
            try
            {
                _value = invoke();
            }
            catch (Exception exception)
            {
                _failure = exception;
            }
        })
        { IsBackground = true };
    }

    /// <summary>Starts the foreign caller.</summary>
    internal void Start() => _thread.Start();

    /// <summary>Waits for a foreign invocation that does not need the owner to pump, then returns its outcome.</summary>
    /// <returns>The invocation result.</returns>
    internal T? Complete()
    {
        if (!_thread.Join(DispatcherLegacyInvokePriorityFixture.ThreadTimeout))
        {
            throw new TimeoutException("The foreign caller did not finish within its timeout.");
        }

        return Outcome();
    }

    /// <summary>Pumps the owner until the foreign invocation finishes, then returns its outcome.</summary>
    /// <param name="dispatcher">The owner dispatcher that must process the queued invocation.</param>
    /// <returns>The invocation result.</returns>
    internal T? PumpUntilComplete(Dispatcher dispatcher)
    {
        var started = Stopwatch.GetTimestamp();
        while (!_thread.Join(TimeSpan.FromMilliseconds(1)))
        {
            dispatcher.Pump();
            if (Stopwatch.GetElapsedTime(started) > DispatcherLegacyInvokePriorityFixture.ThreadTimeout)
            {
                throw new TimeoutException("The foreign caller did not finish while the owner was pumping.");
            }
        }

        return Outcome();
    }

    /// <summary>Rethrows a foreign failure on the observing thread, or returns the value.</summary>
    /// <returns>The invocation result.</returns>
    private T? Outcome()
    {
        if (_failure is not null)
        {
            ExceptionDispatchInfo.Capture(_failure).Throw();
        }

        return _value;
    }
}
