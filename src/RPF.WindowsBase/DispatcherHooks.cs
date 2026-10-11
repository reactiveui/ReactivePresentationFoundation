// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Provides additional event information about dispatcher processing.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "The WPF contract requires the named dispatcher hook delegate.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2304", Justification = "The WPF contract requires the named dispatcher hook delegate.")]
public sealed class DispatcherHooks
{
    /// <summary>Serializes subscription changes without enclosing subscriber callbacks.</summary>
    private readonly Lock _gate = new();

    /// <summary>Stores the current inactivity subscribers.</summary>
    private EventHandler? _dispatcherInactive;

    /// <summary>Stores the current abortion subscribers.</summary>
    private DispatcherHookEventHandler? _operationAborted;

    /// <summary>Stores the current completion subscribers.</summary>
    private DispatcherHookEventHandler? _operationCompleted;

    /// <summary>Stores the current posting subscribers.</summary>
    private DispatcherHookEventHandler? _operationPosted;

    /// <summary>Stores the current priority subscribers.</summary>
    private DispatcherHookEventHandler? _operationPriorityChanged;

    /// <summary>Stores the current execution subscribers.</summary>
    private DispatcherHookEventHandler? _operationStarted;

    /// <summary>Initializes a new instance of the <see cref="DispatcherHooks"/> class.</summary>
    internal DispatcherHooks()
    {
    }

#nullable disable annotations
    /// <summary>Occurs when the dispatcher has no more operations to process.</summary>
    public event EventHandler DispatcherInactive
    {
        add => ChangeHandler(ref _dispatcherInactive, value, true);
        remove => ChangeHandler(ref _dispatcherInactive, value, false);
    }

    /// <summary>Occurs when an operation is aborted.</summary>
    public event DispatcherHookEventHandler OperationAborted
    {
        add => ChangeHandler(ref _operationAborted, value, true);
        remove => ChangeHandler(ref _operationAborted, value, false);
    }

    /// <summary>Occurs when an operation completes.</summary>
    public event DispatcherHookEventHandler OperationCompleted
    {
        add => ChangeHandler(ref _operationCompleted, value, true);
        remove => ChangeHandler(ref _operationCompleted, value, false);
    }

    /// <summary>Occurs when an operation is posted to the dispatcher.</summary>
    public event DispatcherHookEventHandler OperationPosted
    {
        add => ChangeHandler(ref _operationPosted, value, true);
        remove => ChangeHandler(ref _operationPosted, value, false);
    }

    /// <summary>Occurs when the priority of an operation is changed.</summary>
    public event DispatcherHookEventHandler OperationPriorityChanged
    {
        add => ChangeHandler(ref _operationPriorityChanged, value, true);
        remove => ChangeHandler(ref _operationPriorityChanged, value, false);
    }

    /// <summary>Occurs when an operation is invoked.</summary>
    public event DispatcherHookEventHandler OperationStarted
    {
        add => ChangeHandler(ref _operationStarted, value, true);
        remove => ChangeHandler(ref _operationStarted, value, false);
    }
#nullable restore annotations

    /// <summary>Notifies the current immutable inactivity subscriber snapshot.</summary>
    internal void RaiseInactive() => Volatile.Read(ref _dispatcherInactive)?.Invoke(this, EventArgs.Empty);

    /// <summary>Notifies the current immutable aborted subscriber snapshot.</summary>
    /// <param name="operation">The aborted operation.</param>
    internal void RaiseAborted(DispatcherOperation operation) => Volatile.Read(ref _operationAborted)?.Invoke(this, new(operation));

    /// <summary>Notifies the current immutable completed subscriber snapshot.</summary>
    /// <param name="operation">The completed operation.</param>
    internal void RaiseCompleted(DispatcherOperation operation) => Volatile.Read(ref _operationCompleted)?.Invoke(this, new(operation));

    /// <summary>Notifies the current immutable posted subscriber snapshot.</summary>
    /// <param name="operation">The published operation.</param>
    internal void RaisePosted(DispatcherOperation operation) => Volatile.Read(ref _operationPosted)?.Invoke(this, new(operation));

    /// <summary>Notifies the current immutable priority subscriber snapshot.</summary>
    /// <param name="operation">The rekeyed operation.</param>
    internal void RaisePriorityChanged(DispatcherOperation operation) => Volatile.Read(ref _operationPriorityChanged)?.Invoke(this, new(operation));

    /// <summary>Notifies the current immutable started subscriber snapshot.</summary>
    /// <param name="operation">The executing operation.</param>
    internal void RaiseStarted(DispatcherOperation operation) => Volatile.Read(ref _operationStarted)?.Invoke(this, new(operation));

    /// <summary>Publishes one immutable subscription snapshot while serializing concurrent writers.</summary>
    /// <typeparam name="THandler">The event's delegate type.</typeparam>
    /// <param name="handlers">The current subscription snapshot.</param>
    /// <param name="handler">The subscriber to add or remove.</param>
    /// <param name="add">Whether to add rather than remove the subscriber.</param>
    private void ChangeHandler<THandler>(ref THandler? handlers, THandler? handler, bool add)
        where THandler : Delegate
    {
        lock (_gate)
        {
            Volatile.Write(ref handlers, (THandler?)(add ? Delegate.Combine(handlers, handler) : Delegate.Remove(handlers, handler)));
        }
    }
}
