// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace MS.Internal.Documents;

/// <summary>
/// Runs the work that WPF's document grid queues on the dispatcher. While a dispatcher frame runs, the work is queued at its priority as in WPF;
/// without a running frame nothing would deliver it, so it runs at once, as <see cref="System.Windows.Controls.Primitives.DocumentPageView"/> does for the pages it requests.
/// </summary>
internal static class DocumentGridDispatch
{
    /// <summary>Gets whether a dispatcher frame runs on the thread of a dispatcher, which would deliver queued work.</summary>
    /// <param name="dispatcher">The dispatcher.</param>
    /// <returns>Whether work that is queued is delivered later.</returns>
    internal static bool IsQueueing(Dispatcher dispatcher) => dispatcher.FrameDepth > 0;

    /// <summary>Queues work at a priority, or runs it at once when no frame runs.</summary>
    /// <param name="dispatcher">The dispatcher.</param>
    /// <param name="priority">The priority of queued work.</param>
    /// <param name="work">The work.</param>
    /// <returns>The queued operation, or null when the work ran.</returns>
    internal static DispatcherOperation? Run(Dispatcher dispatcher, DispatcherPriority priority, Action work)
    {
        if (IsQueueing(dispatcher))
        {
            return dispatcher.BeginInvoke(work, priority);
        }

        work();
        return null;
    }
}
