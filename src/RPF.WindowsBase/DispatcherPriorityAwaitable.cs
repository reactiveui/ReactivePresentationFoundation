// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from .NET Foundation WPF source, licensed under the MIT license.
namespace System.Windows.Threading;

/// <summary>Provides an awaiter that queues a continuation at a dispatcher priority.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "The canonical WPF awaitable has no equality members; adding them would change its public API.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1014", Justification = "The canonical WPF awaitable is not readonly; preserve its public metadata.")]
public struct DispatcherPriorityAwaitable
{
    /// <summary>The dispatcher captured when yielding.</summary>
    private readonly Dispatcher? _dispatcher;

    /// <summary>The continuation priority.</summary>
    private readonly DispatcherPriority _priority;

    /// <summary>Initializes a new instance of the <see cref="DispatcherPriorityAwaitable"/> struct.</summary>
    /// <param name="dispatcher">The captured dispatcher.</param>
    /// <param name="priority">The continuation priority.</param>
    internal DispatcherPriorityAwaitable(Dispatcher? dispatcher, DispatcherPriority priority)
    {
        _dispatcher = dispatcher;
        _priority = priority;
    }

    /// <summary>Gets an awaiter for the captured dispatcher and priority.</summary>
    /// <returns>The continuation awaiter.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "The canonical WPF GetAwaiter has no readonly metadata; preserve its public contract.")]
    public DispatcherPriorityAwaiter GetAwaiter() => new(_dispatcher, _priority);
}
