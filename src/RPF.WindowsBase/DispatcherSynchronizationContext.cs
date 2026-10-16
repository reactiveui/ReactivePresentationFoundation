// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

#nullable disable annotations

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
    public DispatcherSynchronizationContext(Dispatcher dispatcher, DispatcherPriority priority)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        Dispatcher.ValidatePriority(priority, nameof(priority));
        _dispatcher = dispatcher;
        _priority = priority;
        SetWaitNotificationRequired();
    }

    /// <inheritdoc/>
    public override void Post(SendOrPostCallback d, object state)
    {
        ArgumentNullException.ThrowIfNull(d);
        _ = _dispatcher.BeginInvoke(() => d(state), _priority);
    }

    /// <summary>Invokes a callback synchronously on the owning thread.</summary>
    /// <param name="d">The callback.</param>
    /// <param name="state">The callback state.</param>
    public override void Send(SendOrPostCallback d, object state)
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

    /// <summary>Waits for operating system handles without processing the managed dispatcher queue.</summary>
    /// <param name="waitHandles">The operating system handles to wait for.</param>
    /// <param name="waitAll">Whether all handles must be signaled.</param>
    /// <param name="millisecondsTimeout">The timeout in milliseconds, or -1 to wait indefinitely.</param>
    /// <returns>The satisfied handle index, or the wait timeout result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1426", Justification = "The canonical legacy attribute requires a compiler obsolete-warning pragma.")]
#pragma warning disable SYSLIB0004 // Retains the canonical WindowsBase public method attribute.
    [System.Runtime.ConstrainedExecution.PrePrepareMethod]
#pragma warning restore SYSLIB0004
    public override int Wait(IntPtr[] waitHandles, bool waitAll, int millisecondsTimeout)
        => WaitHelper(waitHandles, waitAll, millisecondsTimeout);
}
