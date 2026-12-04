// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Threading;

namespace RPF.Platform.Windows;

/// <summary>Runs provider work on a dispatcher, as WPF's <c>ElementUtil.Invoke</c> does.</summary>
/// <param name="dispatcher">The dispatcher of the providers.</param>
internal sealed class DispatcherUiaThread(Dispatcher dispatcher) : IUiaThread
{
    /// <inheritdoc/>
    public TResult Invoke<TState, TResult>(TState state, Func<TState, TResult> work) =>
        dispatcher.CheckAccess() ? work(state) : dispatcher.Invoke(() => work(state));
}
