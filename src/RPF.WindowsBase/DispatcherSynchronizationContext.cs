// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Posts asynchronous continuations to a dispatcher.</summary>
public sealed class DispatcherSynchronizationContext : SynchronizationContext
{
    /// <summary>Stores dispatcher.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>Stores the priority used when queueing callbacks.</summary>
    private readonly DispatcherPriority _priority;

    /// <summary>Initializes a new instance of the <see cref="DispatcherSynchronizationContext"/> class.</summary>
    public DispatcherSynchronizationContext()
        : this(Dispatcher.CurrentDispatcher)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherSynchronizationContext"/> class.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    public DispatcherSynchronizationContext(Dispatcher dispatcher)
        : this(dispatcher, DispatcherPriority.Normal)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherSynchronizationContext"/> class.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="priority">The priority used for queued callbacks.</param>
#nullable disable annotations
    public DispatcherSynchronizationContext(Dispatcher dispatcher, DispatcherPriority priority)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        Dispatcher.ValidatePriority(priority, nameof(priority));
        _dispatcher = dispatcher;
        _priority = priority;
    }

    /// <inheritdoc/>
    public override void Post(SendOrPostCallback d, object? state)
    {
        ArgumentNullException.ThrowIfNull(d);
        _ = _dispatcher.BeginInvoke(() => d(state), _priority);
    }

    /// <summary>Invokes a callback synchronously on the owning thread.</summary>
    /// <param name="d">The callback.</param>
    /// <param name="state">The callback state.</param>
    public override void Send(SendOrPostCallback d, object? state)
    {
        ArgumentNullException.ThrowIfNull(d);
        if (_dispatcher.CheckAccess())
        {
            _dispatcher.InvokeSynchronizationCallback(d, state);
            return;
        }

        var operation = _dispatcher.InvokeAsync(() => _dispatcher.InvokeSynchronizationCallback(d, state), _priority);
        _ = operation.Wait();
        operation.Task.GetAwaiter().GetResult();
    }

    /// <inheritdoc/>
    public override SynchronizationContext CreateCopy() => new DispatcherSynchronizationContext(_dispatcher, _priority);
}
