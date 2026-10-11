// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Threading;

/// <summary>Invokes delegates synchronously with their argument lists and legacy exception route.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Executes a delegate synchronously at normal priority.</summary>
    /// <param name="method">The delegate.</param>
    /// <param name="args">The delegate arguments, or null for no arguments.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    public object Invoke(Delegate method, params object[] args)
#nullable restore annotations
        => LegacyInvoke(method, DispatcherPriority.Normal, Timeout.InfiniteTimeSpan, args);

    /// <summary>Executes a delegate at normal priority with a bounded wait to start.</summary>
    /// <param name="method">The delegate.</param>
    /// <param name="timeout">The maximum wait to start, or an infinite duration.</param>
    /// <param name="args">The delegate arguments, or null for no arguments.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    public object Invoke(Delegate method, TimeSpan timeout, params object[] args)
#nullable restore annotations
        => LegacyInvoke(method, DispatcherPriority.Normal, timeout, args);

    /// <summary>Executes a delegate at the requested priority with a bounded wait to start.</summary>
    /// <param name="method">The delegate.</param>
    /// <param name="timeout">The maximum wait to start, or an infinite duration.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="args">The delegate arguments, or null for no arguments.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    public object Invoke(Delegate method, TimeSpan timeout, DispatcherPriority priority, params object[] args)
#nullable restore annotations
        => LegacyInvoke(method, priority, timeout, args);

    /// <summary>Executes a delegate synchronously at the requested priority.</summary>
    /// <param name="method">The delegate.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="args">The delegate arguments, or null for no arguments.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    public object Invoke(Delegate method, DispatcherPriority priority, params object[] args)
#nullable restore annotations
        => LegacyInvoke(method, priority, Timeout.InfiniteTimeSpan, args);

    /// <summary>Executes a parameterless delegate synchronously.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="method">The delegate.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object Invoke(DispatcherPriority priority, Delegate method)
#nullable restore annotations
        => LegacyInvoke(method, priority, Timeout.InfiniteTimeSpan, null);

    /// <summary>Executes a delegate with one argument synchronously.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="method">The delegate.</param>
    /// <param name="arg">The single argument, which can be null.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object Invoke(DispatcherPriority priority, Delegate method, object arg)
#nullable restore annotations
        => LegacyInvoke(method, priority, Timeout.InfiniteTimeSpan, [arg]);

    /// <summary>Executes a delegate with a first argument and additional arguments synchronously.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="method">The delegate.</param>
    /// <param name="arg">The first argument, which can be null.</param>
    /// <param name="args">The additional arguments.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object Invoke(DispatcherPriority priority, Delegate method, object arg, params object[] args)
#nullable restore annotations
        => LegacyInvoke(method, priority, Timeout.InfiniteTimeSpan, CombineLegacyArguments(arg, args));

    /// <summary>Executes a parameterless delegate with a bounded wait to start.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="timeout">The maximum wait to start, or an infinite duration.</param>
    /// <param name="method">The delegate.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object Invoke(DispatcherPriority priority, TimeSpan timeout, Delegate method)
#nullable restore annotations
        => LegacyInvoke(method, priority, timeout, null);

    /// <summary>Executes a delegate with one argument and a bounded wait to start.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="timeout">The maximum wait to start, or an infinite duration.</param>
    /// <param name="method">The delegate.</param>
    /// <param name="arg">The single argument, which can be null.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object Invoke(DispatcherPriority priority, TimeSpan timeout, Delegate method, object arg)
#nullable restore annotations
        => LegacyInvoke(method, priority, timeout, [arg]);

    /// <summary>Executes a delegate with multiple arguments and a bounded wait to start.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="timeout">The maximum wait to start, or an infinite duration.</param>
    /// <param name="method">The delegate.</param>
    /// <param name="arg">The first argument, which can be null.</param>
    /// <param name="args">The additional arguments.</param>
    /// <returns>The delegate result, or null when no result is available.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object Invoke(DispatcherPriority priority, TimeSpan timeout, Delegate method, object arg, params object[] args)
#nullable restore annotations
        => LegacyInvoke(method, priority, timeout, CombineLegacyArguments(arg, args));

    /// <summary>Prepends the distinct first argument without mutating the supplied argument array.</summary>
    /// <param name="arg">The first argument.</param>
    /// <param name="args">The remaining arguments.</param>
    /// <returns>The complete argument list.</returns>
    private static object?[] CombineLegacyArguments(object? arg, object?[]? args)
        => args is null ? [arg] : [arg, .. args];

    /// <summary>Uses the shared synchronous scheduling core with the existing legacy operation route.</summary>
    /// <param name="method">The delegate.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="timeout">The maximum wait to start.</param>
    /// <param name="args">The complete argument list.</param>
    /// <returns>The result, or null for a handled failure, abort, or timeout.</returns>
    private object? LegacyInvoke(Delegate method, DispatcherPriority priority, TimeSpan timeout, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(method);
        timeout = ValidateInvocation(method, priority, timeout);
        if (priority == DispatcherPriority.Inactive)
        {
            throw new ArgumentException("An inactive priority cannot be invoked synchronously.", nameof(priority));
        }

        if (CheckAccess() && priority == DispatcherPriority.Send)
        {
            var previous = EnterOperationSynchronizationContext(priority);
            try
            {
                return InvokeLegacyDelegate(method, args);
            }
            catch (Exception exception)
            {
                HandleUnhandledException(exception);
                return null;
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previous);
            }
        }

        var operation = new DispatcherDelegateOperation(this, () => InvokeLegacyDelegate(method, args), priority, observeFailure: true);
        InvokeOperation(operation, timeout, throwOnTimeout: false, CancellationToken.None);
        return operation.Result;
    }
}
