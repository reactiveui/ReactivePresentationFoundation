// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Connects the dispatcher queue and timer deadlines to the presentation loop.</summary>
public sealed partial class Dispatcher
{
    /// <summary>The optional thread-safe wake signal for the application loop.</summary>
    private Action? _presentationWake;

    /// <summary>Sets or removes the wake signal for the running application.</summary>
    /// <param name="wake">The native event-loop signal, or null.</param>
    internal void SetPresentationWake(Action? wake) => Volatile.Write(ref _presentationWake, wake);

    /// <summary>Interrupts the application's wait after work is made available.</summary>
    internal void WakePresentationLoop() => Volatile.Read(ref _presentationWake)?.Invoke();

    /// <summary>Gets how long the native loop can wait before managed work is due.</summary>
    /// <returns>The rounded-up millisecond deadline, or minus one if there is no pending deadline.</returns>
    internal int GetPresentationWaitTimeout()
    {
        long? next = null;
        lock (_gate)
        {
            if (_queue.TryPeek(out var operation, out _) && operation.Priority != DispatcherPriority.Inactive)
            {
                return 0;
            }

            if (_delayed.TryPeek(out _, out var key))
            {
                next = key.Due;
            }

            for (var index = 0; index < _timers.Count; index++)
            {
                if (_timers[index].NextPresentationTick is { } due && (next is null || due < next))
                {
                    next = due;
                }
            }
        }

        if (next is not { } deadline)
        {
            return Timeout.Infinite;
        }

        var remaining = deadline - Timestamp;
        return remaining <= 0 ? 0 : (int)Math.Min(int.MaxValue, ((remaining - 1) / TimeSpan.TicksPerMillisecond) + 1);
    }
}
