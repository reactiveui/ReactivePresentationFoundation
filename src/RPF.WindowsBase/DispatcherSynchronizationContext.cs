// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/DispatcherSynchronizationContext.cs.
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

    /// <summary>Asynchronously invokes the callback at the stored priority, routing failures to the dispatcher.</summary>
    /// <param name="d">The callback.</param>
    /// <param name="state">The callback state.</param>
    public override void Post(SendOrPostCallback d, object state) => _ = _dispatcher.BeginInvoke(_priority, d, state);

    /// <summary>Synchronously invokes the callback; on the dispatcher thread it runs inline at send priority unless the inline switch is off.</summary>
    /// <param name="d">The callback.</param>
    /// <param name="state">The callback state.</param>
    public override void Send(SendOrPostCallback d, object state)
    {
        // Same thread: use send priority to avoid any reentrancy. Cross thread: use the stored priority.
        var inline = BaseCompatibilityPreferences.GetInlineDispatcherSynchronizationContextSend() && _dispatcher.CheckAccess();
        _ = _dispatcher.Invoke(inline ? DispatcherPriority.Send : _priority, d, state);
    }

    /// <summary>Creates a copy of this context, honouring the reuse and priority-flow switches.</summary>
    /// <returns>This instance when instances are reused; otherwise a new context.</returns>
    public override SynchronizationContext CreateCopy()
    {
        if (BaseCompatibilityPreferences.GetReuseDispatcherSynchronizationContextInstance())
        {
            return this;
        }

        var priority = BaseCompatibilityPreferences.GetFlowDispatcherSynchronizationContextPriority() ? _priority : DispatcherPriority.Normal;
        return new DispatcherSynchronizationContext(_dispatcher, priority);
    }

    /// <summary>Waits for operating system handles; while processing is disabled the wait never pumps messages.</summary>
    /// <param name="waitHandles">The operating system handles to wait for.</param>
    /// <param name="waitAll">Whether all handles must be signaled.</param>
    /// <param name="millisecondsTimeout">The timeout in milliseconds, or -1 to wait indefinitely.</param>
    /// <returns>The satisfied handle index, or the wait timeout result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1426", Justification = "The canonical legacy attribute requires a compiler obsolete-warning pragma.")]
#pragma warning disable SYSLIB0004 // Retains the canonical WindowsBase public method attribute.
    [System.Runtime.ConstrainedExecution.PrePrepareMethod]
#pragma warning restore SYSLIB0004
    public override int Wait(IntPtr[] waitHandles, bool waitAll, int millisecondsTimeout)
    {
        // While processing is disabled call the operating system directly: the default runtime wait pumps messages under contention.
        return _dispatcher.IsProcessingDisabled && OperatingSystem.IsWindows()
            ? DispatcherProcessingDisabledWait.WaitForMultipleObjects(waitHandles, waitAll, millisecondsTimeout)
            : WaitHelper(waitHandles, waitAll, millisecondsTimeout);
    }
}
