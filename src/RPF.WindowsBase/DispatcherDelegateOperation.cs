// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Preserves the result and legacy exception route of an existing delegate invocation.</summary>
internal sealed class DispatcherDelegateOperation : DispatcherOperation
{
    /// <summary>Initializes a new instance of the <see cref="DispatcherDelegateOperation"/> class.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="callback">The existing delegate invocation.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="observeFailure">Whether to observe failures on a private synchronous invocation task.</param>
    internal DispatcherDelegateOperation(Dispatcher dispatcher, Func<object?> callback, DispatcherPriority priority, bool observeFailure = false)
        : base(dispatcher, callback, priority, true, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously), observeFailure)
    {
    }

    /// <summary>Invokes the existing delegate and preserves its actual result.</summary>
    /// <returns>The delegate's result.</returns>
#nullable disable annotations
    protected override object InvokeDelegateCore()
#nullable restore annotations
        => ((Func<object?>)Callback)();
}
