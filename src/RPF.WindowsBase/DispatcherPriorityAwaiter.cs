// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from .NET Foundation WPF source, licensed under the MIT license.
using System.Runtime.CompilerServices;

namespace System.Windows.Threading;

/// <summary>Queues an asynchronous continuation to a captured dispatcher.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "The canonical WPF awaiter has no equality members; adding them would change its public API.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1014", Justification = "The canonical WPF awaiter is not readonly; preserve its public metadata.")]
public struct DispatcherPriorityAwaiter : INotifyCompletion
{
    /// <summary>The dispatcher captured when yielding.</summary>
    private readonly Dispatcher? _dispatcher;

    /// <summary>The continuation priority.</summary>
    private readonly DispatcherPriority _priority;

    /// <summary>Initializes a new instance of the <see cref="DispatcherPriorityAwaiter"/> struct.</summary>
    /// <param name="dispatcher">The captured dispatcher.</param>
    /// <param name="priority">The continuation priority.</param>
    internal DispatcherPriorityAwaiter(Dispatcher? dispatcher, DispatcherPriority priority)
    {
        _dispatcher = dispatcher;
        _priority = priority;
    }

    /// <summary>Gets a value indicating whether the awaiter has completed; always false.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "The canonical WPF IsCompleted accessor has no readonly metadata; preserve its public contract.")]
    public bool IsCompleted => false;

    /// <summary>Completes the yield without producing a result.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "The canonical WPF GetResult has no readonly metadata; preserve its public contract.")]
    public void GetResult()
    {
        // Yield only schedules the continuation, so there is no result or completion work.
    }

    /// <summary>Queues the continuation to the captured dispatcher at the requested priority.</summary>
    /// <param name="continuation">The continuation to queue.</param>
    /// <exception cref="InvalidOperationException">The awaiter was not obtained from a dispatcher yield.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="continuation"/> is null.</exception>
#nullable disable annotations
    public void OnCompleted(Action continuation)
#nullable restore annotations
    {
        if (_dispatcher is null)
        {
            throw new InvalidOperationException("The dispatcher priority awaiter is not initialized.");
        }

        _dispatcher.PostYieldContinuation(continuation, _priority);
    }
}
