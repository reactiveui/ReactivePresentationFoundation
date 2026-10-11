// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Invokes callbacks synchronously through the owning dispatcher.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Executes an action synchronously at send priority.</summary>
    /// <param name="callback">The callback.</param>
#nullable disable annotations
    public void Invoke(Action callback)
#nullable restore annotations
        => Invoke(callback, DispatcherPriority.Send, CancellationToken.None, Timeout.InfiniteTimeSpan);

    /// <summary>Executes an action synchronously at the requested priority.</summary>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
#nullable disable annotations
    public void Invoke(Action callback, DispatcherPriority priority)
#nullable restore annotations
        => Invoke(callback, priority, CancellationToken.None, Timeout.InfiniteTimeSpan);

    /// <summary>Executes a cancellable action synchronously.</summary>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="cancellationToken">Cancellation before execution.</param>
#nullable disable annotations
    public void Invoke(Action callback, DispatcherPriority priority, CancellationToken cancellationToken)
#nullable restore annotations
        => Invoke(callback, priority, cancellationToken, Timeout.InfiniteTimeSpan);

    /// <summary>Executes an action synchronously, bounding the wait for execution to start.</summary>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="cancellationToken">Cancellation before execution.</param>
    /// <param name="timeout">The maximum wait to start, or an infinite duration.</param>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1068", Justification = "Verified WPF metadata places cancellationToken before timeout in this canonical overload.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1315", Justification = "The canonical synchronous Invoke API retrieves the result only after waiting for completion.")]
    public void Invoke(Action callback, DispatcherPriority priority, CancellationToken cancellationToken, TimeSpan timeout)
#nullable restore annotations
    {
        timeout = ValidateInvocation(callback, priority, timeout);
        if (CheckAccess() && priority == DispatcherPriority.Send && !cancellationToken.IsCancellationRequested)
        {
            InvokeSendFastPath(callback);
            return;
        }

        var operation = new DispatcherOperation(this, callback, priority, false);
        InvokeOperation(operation, timeout, throwOnTimeout: true, cancellationToken);
        operation.Task.GetAwaiter().GetResult();
    }

    /// <summary>Executes a function synchronously at send priority.</summary>
    /// <typeparam name="TResult">The callback result type.</typeparam>
    /// <param name="callback">The callback.</param>
    /// <returns>The callback result.</returns>
#nullable disable annotations
    public TResult Invoke<TResult>(Func<TResult> callback)
#nullable restore annotations
        => Invoke(callback, DispatcherPriority.Send, CancellationToken.None, Timeout.InfiniteTimeSpan);

    /// <summary>Executes a function synchronously at the requested priority.</summary>
    /// <typeparam name="TResult">The callback result type.</typeparam>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <returns>The callback result.</returns>
#nullable disable annotations
    public TResult Invoke<TResult>(Func<TResult> callback, DispatcherPriority priority)
#nullable restore annotations
        => Invoke(callback, priority, CancellationToken.None, Timeout.InfiniteTimeSpan);

    /// <summary>Executes a cancellable function synchronously.</summary>
    /// <typeparam name="TResult">The callback result type.</typeparam>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="cancellationToken">Cancellation before execution.</param>
    /// <returns>The callback result.</returns>
#nullable disable annotations
    public TResult Invoke<TResult>(Func<TResult> callback, DispatcherPriority priority, CancellationToken cancellationToken)
#nullable restore annotations
        => Invoke(callback, priority, cancellationToken, Timeout.InfiniteTimeSpan);

    /// <summary>Executes a function synchronously, bounding the wait for execution to start.</summary>
    /// <typeparam name="TResult">The callback result type.</typeparam>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="cancellationToken">Cancellation before execution.</param>
    /// <param name="timeout">The maximum wait to start, or an infinite duration.</param>
    /// <returns>The callback result.</returns>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1068", Justification = "Verified WPF metadata places cancellationToken before timeout in this canonical overload.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1315", Justification = "The canonical synchronous Invoke API retrieves the result only after waiting for completion.")]
    public TResult Invoke<TResult>(Func<TResult> callback, DispatcherPriority priority, CancellationToken cancellationToken, TimeSpan timeout)
#nullable restore annotations
    {
        timeout = ValidateInvocation(callback, priority, timeout);
        if (CheckAccess() && priority == DispatcherPriority.Send && !cancellationToken.IsCancellationRequested)
        {
            return InvokeSendFastPath(callback);
        }

        var operation = new DispatcherOperation<TResult>(this, callback, priority);
        InvokeOperation(operation, timeout, throwOnTimeout: true, cancellationToken);
        return operation.Task.GetAwaiter().GetResult();
    }

    /// <summary>Runs an owner-thread send-priority callback directly under the operation synchronization context.</summary>
    /// <param name="callback">The callback.</param>
    private void InvokeSendFastPath(Action callback)
    {
        var previous = EnterOperationSynchronizationContext(DispatcherPriority.Send);
        try
        {
            callback();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>Runs an owner-thread send-priority function directly under the operation synchronization context.</summary>
    /// <typeparam name="TResult">The callback result type.</typeparam>
    /// <param name="callback">The callback.</param>
    /// <returns>The callback result.</returns>
    private TResult InvokeSendFastPath<TResult>(Func<TResult> callback)
    {
        var previous = EnterOperationSynchronizationContext(DispatcherPriority.Send);
        try
        {
            return callback();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>Validates arguments before publishing work or invoking a callback.</summary>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The requested priority.</param>
    /// <param name="timeout">The caller's maximum wait.</param>
    /// <returns>The validated timeout, normalizing owner-thread negative durations.</returns>
    private TimeSpan ValidateInvocation(Delegate callback, DispatcherPriority priority, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(callback);
        ValidatePriority(priority, nameof(priority));
        if (timeout < TimeSpan.Zero && timeout != Timeout.InfiniteTimeSpan)
        {
            if (!CheckAccess())
            {
                throw new ArgumentOutOfRangeException(nameof(timeout));
            }

            return Timeout.InfiniteTimeSpan;
        }

        return timeout;
    }

    /// <summary>Publishes synchronous work and waits until execution finishes or cancellation wins.</summary>
    /// <param name="operation">The unpublished callback operation.</param>
    /// <param name="timeout">The maximum wait for execution to start.</param>
    /// <param name="throwOnTimeout">Whether pending timeout throws instead of returning an aborted operation.</param>
    /// <param name="cancellationToken">Cancellation before execution.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2016", Justification = "Cleanup uses public Abort; token cancellation is registered separately.")]
    private void InvokeOperation(DispatcherOperation operation, TimeSpan timeout, bool throwOnTimeout, CancellationToken cancellationToken)
    {
        _ = PostOperation(operation, cancellationToken: cancellationToken);

        try
        {
            _ = operation.Wait(timeout);
            if (operation.Abort())
            {
                if (throwOnTimeout)
                {
                    throw new TimeoutException("The dispatcher operation did not start within the specified timeout.");
                }

                return;
            }

            // A timeout cannot interrupt a callback that has already started.
            _ = operation.Wait();
        }
        catch
        {
            _ = operation.Abort();
            throw;
        }
    }
}
