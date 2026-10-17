// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Queues owner-thread shutdown through the ordinary dispatcher priority queue.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Initiates shutdown asynchronously at the requested priority.</summary>
    /// <param name="priority">The priority at which to begin shutting down the dispatcher.</param>
    public void BeginInvokeShutdown(DispatcherPriority priority)
    {
        ValidatePriority(priority, nameof(priority));
        var operation = new DispatcherOperation(this, InvokeShutdown, priority, useUnhandledException: true);
        _ = PostOperation(operation);
    }
}
