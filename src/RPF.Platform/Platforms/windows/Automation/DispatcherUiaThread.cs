// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Threading;

namespace RPF.Platform.Windows;

/// <summary>Runs provider work on a dispatcher, as WPF's <c>ElementUtil.Invoke</c> does.</summary>
/// <param name="dispatcher">The dispatcher of the providers.</param>
internal sealed class DispatcherUiaThread(Dispatcher dispatcher) : IUiaThread
{
    /// <summary>The thread objects of the dispatchers that were asked for; an entry lives as long as its dispatcher.</summary>
    private static readonly ConditionalWeakTable<Dispatcher, DispatcherUiaThread> Threads = [];

    /// <summary>Creates the thread object of a dispatcher.</summary>
    private static readonly ConditionalWeakTable<Dispatcher, DispatcherUiaThread>.CreateValueCallback Create = static owner => new(owner);

    /// <inheritdoc/>
    public TResult Invoke<TState, TResult>(TState state, Func<TState, TResult> work) =>
        dispatcher.CheckAccess() ? work(state) : dispatcher.Invoke(() => work(state));

    /// <summary>Gets the thread object of a dispatcher, which is the same for every call while the dispatcher lives.</summary>
    /// <param name="dispatcher">The dispatcher of the providers.</param>
    /// <returns>The thread object.</returns>
    internal static DispatcherUiaThread For(Dispatcher dispatcher) => Threads.GetValue(dispatcher, Create);
}
