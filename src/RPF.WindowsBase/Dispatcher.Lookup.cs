// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Threading;

/// <summary>Provides non-creating discovery of a thread's canonical dispatcher.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Associates threads with their canonical dispatcher without retaining either object.</summary>
    private static readonly ConditionalWeakTable<Thread, WeakReference<Dispatcher>> ThreadDispatchers = new();

    /// <summary>Gets the existing dispatcher associated with the specified thread without creating one.</summary>
    /// <param name="thread">The thread whose dispatcher is requested.</param>
    /// <returns>The dispatcher published by <see cref="CurrentDispatcher"/>, or null if none remains available.</returns>
    /// <remarks>
    /// Independently constructed dispatchers do not replace the thread's canonical dispatcher.
    /// Shutdown does not remove the association. After thread termination the dispatcher remains
    /// discoverable while another reference keeps it alive; the association does not retain it.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="thread"/> is null.</exception>
#nullable disable annotations
    public static Dispatcher FromThread(Thread thread)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(thread);
        return ThreadDispatchers.TryGetValue(thread, out var reference) && reference.TryGetTarget(out var dispatcher)
            ? dispatcher
            : null;
    }

    /// <summary>Creates and publishes the dispatcher cached by the owner thread.</summary>
    /// <returns>The newly associated dispatcher.</returns>
    private static Dispatcher CreateCurrentDispatcher()
    {
        var dispatcher = new Dispatcher();
        ThreadDispatchers.Add(Thread.CurrentThread, new(dispatcher));
        return dispatcher;
    }
}
