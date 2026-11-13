// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Threading;

/// <summary>Queues legacy delegate invocations with WPF argument conventions.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Marks a failure whose dispatcher route has already been published, so the pump propagates it without routing again.</summary>
    private const string LegacyRoutedFailureKey = "RPF.WindowsBase.Threading.Dispatcher.LegacyRoutedFailure";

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

    /// <summary>Queues a framework-owned legacy delegate while observing its private completion task.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="method">The parameterless delegate to invoke.</param>
    /// <returns>The queued or aborted legacy operation.</returns>
    internal DispatcherOperation BeginInvokeOwned(DispatcherPriority priority, Delegate method)
        => BeginLegacyDelegate(priority, method, null, observeFailure: true);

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
    /// <param name="observeFailure">Whether the framework owns the completion task and must observe its failure.</param>
    /// <returns>The queued operation, including an aborted operation after shutdown.</returns>
    private DispatcherDelegateOperation BeginLegacyDelegate(DispatcherPriority priority, Delegate method, object?[]? args, bool observeFailure = false)
    {
        ValidatePriority(priority, nameof(priority));
        ArgumentNullException.ThrowIfNull(method);
        var operation = new DispatcherDelegateOperation(this, () => InvokeLegacyCallback(method, args), priority, observeFailure);
        _ = PostOperation(operation);
        return operation;
    }

    /// <summary>Invokes a queued legacy callback and routes its failure exactly once.</summary>
    /// <param name="method">The delegate to invoke.</param>
    /// <param name="args">The complete argument list, or null for no arguments.</param>
    /// <returns>The callback result, or null when a handler accepted its failure.</returns>
    private object? InvokeLegacyCallback(Delegate method, object?[]? args)
    {
        try
        {
            return InvokeLegacyDelegate(method, args);
        }
        catch (Exception exception)
        {
            // WPF completes a legacy operation whose failure a handler accepts, and propagates an unhandled failure.
            if (RouteLegacyFailure(exception) is { } propagated)
            {
                propagated.Data[LegacyRoutedFailureKey] = true;
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(propagated).Throw();
            }

            return null;
        }
    }

    /// <summary>Publishes a legacy failure through the dispatcher route.</summary>
    /// <param name="failure">The failure raised by the callback.</param>
    /// <returns>The exception to propagate, or null when a handler accepted the failure.</returns>
    private Exception? RouteLegacyFailure(Exception failure)
    {
        try
        {
            return RaiseUnhandledException(failure) ? null : failure;
        }
        catch (Exception handlerFailure)
        {
            return handlerFailure;
        }
    }
}
