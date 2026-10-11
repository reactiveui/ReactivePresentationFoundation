// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from .NET Foundation WPF source, licensed under the MIT license.
using System.ComponentModel;

namespace System.Windows.Threading;

/// <summary>Provides asynchronous yielding to an existing thread dispatcher.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Yields execution to the current dispatcher at background priority.</summary>
    /// <returns>An awaitable that queues the continuation.</returns>
    public static DispatcherPriorityAwaitable Yield() => Yield(DispatcherPriority.Background);

    /// <summary>Yields execution to the current dispatcher at the specified priority.</summary>
    /// <param name="priority">The continuation priority.</param>
    /// <returns>An awaitable that captures the existing dispatcher.</returns>
    /// <exception cref="InvalidEnumArgumentException">The priority is invalid.</exception>
    /// <exception cref="InvalidOperationException">The current thread has no dispatcher.</exception>
    public static DispatcherPriorityAwaitable Yield(DispatcherPriority priority)
    {
        ValidatePriority(priority, nameof(priority));
        var dispatcher = FromThread(Thread.CurrentThread)
            ?? throw new InvalidOperationException("The current thread does not have an available dispatcher.");

        return new(dispatcher, priority);
    }

    /// <summary>Posts a yield continuation without throwing when shutdown rejects the operation.</summary>
    /// <param name="callback">The continuation.</param>
    /// <param name="priority">The continuation priority.</param>
    internal void PostYieldContinuation(Action callback, DispatcherPriority priority)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var operation = new DispatcherOperation(this, callback, priority, useUnhandledException: false);
        _ = PostOperation(operation);
    }
}
