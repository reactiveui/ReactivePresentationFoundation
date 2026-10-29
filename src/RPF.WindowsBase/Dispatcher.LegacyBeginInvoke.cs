// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Threading;

/// <summary>Queues legacy delegate invocations with WPF argument conventions.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Queues a delegate with an explicit priority and argument array.</summary>
    /// <param name="method">The delegate to invoke.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="args">The arguments, or null for no arguments.</param>
    /// <returns>The queued or aborted operation.</returns>
#nullable disable annotations
    public DispatcherOperation BeginInvoke(Delegate method, DispatcherPriority priority, params object[] args)
#nullable restore annotations
        => BeginLegacyDelegate(priority, method, args);

    /// <summary>Queues a delegate with one argument at the specified priority.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="method">The delegate to invoke.</param>
    /// <param name="arg">The single argument, which can be null.</param>
    /// <returns>The queued or aborted operation.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public DispatcherOperation BeginInvoke(DispatcherPriority priority, Delegate method, object arg)
#nullable restore annotations
        => BeginLegacyDelegate(priority, method, [arg]);

    /// <summary>Queues a delegate with a first argument and additional arguments.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="method">The delegate to invoke.</param>
    /// <param name="arg">The first argument.</param>
    /// <param name="args">The additional arguments.</param>
    /// <returns>The queued or aborted operation.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public DispatcherOperation BeginInvoke(DispatcherPriority priority, Delegate method, object arg, params object[] args)
#nullable restore annotations
        => BeginLegacyDelegate(priority, method, args is null ? [arg, null] : [arg, .. args]);

    /// <summary>Uses WPF's direct paths for common callbacks before the general delegate fallback.</summary>
    /// <param name="method">The captured delegate.</param>
    /// <param name="args">The complete argument list.</param>
    /// <returns>The delegate result, or null for a void callback.</returns>
    private static object? InvokeLegacyDelegate(Delegate method, object?[]? args)
    {
        if (args is null or { Length: 0 } && method is Action action)
        {
            action();
            return null;
        }

        if (args is { Length: 1 })
        {
            if (method is DispatcherOperationCallback callback)
            {
                return callback(args[0]!);
            }

            if (method is SendOrPostCallback sendOrPost)
            {
                sendOrPost(args[0]);
                return null;
            }
        }

        return method.DynamicInvoke(args);
    }

    /// <summary>Validates and publishes a legacy invocation at the requested priority.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="method">The delegate to invoke.</param>
    /// <param name="args">The complete argument list, or null for no arguments.</param>
    /// <returns>The queued operation, including an aborted operation after shutdown.</returns>
    private DispatcherDelegateOperation BeginLegacyDelegate(DispatcherPriority priority, Delegate method, object?[]? args)
    {
        ValidatePriority(priority, nameof(priority));
        ArgumentNullException.ThrowIfNull(method);
        var operation = new DispatcherDelegateOperation(this, () => InvokeLegacyDelegate(method, args), priority);
        _ = PostOperation(operation);
        return operation;
    }
}
