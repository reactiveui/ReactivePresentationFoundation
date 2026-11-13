// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Tracks completion, cancellation, and the result of a queued callback.</summary>
/// <typeparam name="TResult">The callback's result type.</typeparam>
[System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1649", Justification = "The canonical generic and nongeneric types have the same name; this file distinguishes their arity.")]
#nullable disable annotations
public class DispatcherOperation<TResult> : DispatcherOperation
{
#nullable restore annotations
    /// <summary>Initializes a new instance of the <see cref="DispatcherOperation{TResult}"/> class.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    internal DispatcherOperation(Dispatcher dispatcher, Func<TResult> callback, DispatcherPriority priority)
        : base(dispatcher, callback, priority, false, new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously))
    {
    }

    /// <summary>Gets the callback result, propagating cancellation or its original failure.</summary>
#nullable disable annotations
    public new TResult Result
#nullable restore annotations
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Performance",
            "PSH1315",
            Justification = "Canonical synchronous Result pumps before retrieving its completed task outcome.")]
        get
        {
            _ = Wait();
            return Task.GetAwaiter().GetResult();
        }
    }

    /// <summary>Gets the callback's typed completion task.</summary>
#nullable disable annotations
    public new Task<TResult> Task
#nullable restore annotations
        => (Task<TResult>)DispatcherOperationTasks.Track(((TaskCompletionSource<TResult>)CompletionSource).Task, this);

    /// <inheritdoc/>
    internal override Task CompletionTask => ((TaskCompletionSource<TResult>)CompletionSource).Task;

    /// <summary>Gets an awaiter for the callback result.</summary>
    /// <returns>The typed completion awaiter.</returns>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
#nullable disable annotations
    public new System.Runtime.CompilerServices.TaskAwaiter<TResult> GetAwaiter()
#nullable restore annotations
        => Task.GetAwaiter();

    /// <inheritdoc/>
    internal override void CompleteResult(object? result) => ((TaskCompletionSource<TResult>)CompletionSource).TrySetResult((TResult)result!);

    /// <inheritdoc/>
    internal override void CompleteException(Exception exception) => ((TaskCompletionSource<TResult>)CompletionSource).TrySetException(exception);

    /// <inheritdoc/>
    internal override void CompleteCanceled(CancellationToken cancellationToken) => ((TaskCompletionSource<TResult>)CompletionSource).TrySetCanceled(cancellationToken);

    /// <inheritdoc/>
#nullable disable annotations
    protected override object InvokeDelegateCore()
#nullable restore annotations
        => ((Func<TResult>)Callback)();
}
