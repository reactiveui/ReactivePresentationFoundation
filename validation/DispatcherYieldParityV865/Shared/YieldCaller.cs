// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Threading;

namespace RPF.Validation.DispatcherYieldParityV865;

/// <summary>Compiles unchanged against genuine WPF and the RPF implementation.</summary>
public static class YieldCaller
{
    /// <summary>Captures the default yield awaitable.</summary>
    /// <returns>The captured awaitable.</returns>
    public static DispatcherPriorityAwaitable Capture() => Dispatcher.Yield();

    /// <summary>Captures a selected priority.</summary>
    /// <param name="priority">The priority.</param>
    /// <returns>The captured awaitable.</returns>
    public static DispatcherPriorityAwaitable CapturePriority(DispatcherPriority priority) => Dispatcher.Yield(priority);

    /// <summary>Consumes the complete awaiter contract through its standard interface.</summary>
    /// <param name="awaitable">The captured awaitable.</param>
    /// <param name="continuation">The queued continuation.</param>
    /// <returns>Whether the awaiter reports completion.</returns>
    public static bool Queue(DispatcherPriorityAwaitable awaitable, Action continuation)
    {
        var awaiter = awaitable.GetAwaiter();
        awaiter.GetResult();
        INotifyCompletion completion = awaiter;
        completion.OnCompleted(continuation);
        return awaiter.IsCompleted;
    }

    /// <summary>Uses compiler generated asynchronous continuation registration.</summary>
    /// <param name="continuation">The continuation.</param>
    /// <returns>The asynchronous completion task.</returns>
    public static async Task Await(Action continuation)
    {
        await Dispatcher.Yield();
        continuation();
    }
}
