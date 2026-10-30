// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Holds the dispatcher synchronization-context preferences.</summary>
public static partial class BaseCompatibilityPreferences
{
    /// <summary>Backs ReuseDispatcherSynchronizationContextInstance; the .NET Core default is false.</summary>
    private static bool _reuseDispatcherSynchronizationContextInstance;

    /// <summary>Backs FlowDispatcherSynchronizationContextPriority; the .NET Core default is true.</summary>
    private static bool _flowDispatcherSynchronizationContextPriority = true;

    /// <summary>Backs InlineDispatcherSynchronizationContextSend; the .NET Core default is true.</summary>
    private static bool _inlineDispatcherSynchronizationContextSend = true;

    /// <summary>
    /// Gets or sets whether the dispatcher reuses one synchronization-context instance for each operation.
    /// Reuse can run continuations on the wrong thread, so the default is false.
    /// </summary>
    /// <remarks>Changes are rejected once the preference has been read by the framework.</remarks>
    public static bool ReuseDispatcherSynchronizationContextInstance
    {
        get => _reuseDispatcherSynchronizationContextInstance;
        set
        {
            lock (_lockObject)
            {
                ThrowIfSealed(nameof(ReuseDispatcherSynchronizationContextInstance));
                _reuseDispatcherSynchronizationContextInstance = value;
            }
        }
    }

    /// <summary>
    /// Gets or sets whether a dispatcher synchronization context resumes at the priority of the operation that is running.
    /// The default is true.
    /// </summary>
    /// <remarks>Changes are rejected once the preference has been read by the framework.</remarks>
    public static bool FlowDispatcherSynchronizationContextPriority
    {
        get => _flowDispatcherSynchronizationContextPriority;
        set
        {
            lock (_lockObject)
            {
                ThrowIfSealed(nameof(FlowDispatcherSynchronizationContextPriority));
                _flowDispatcherSynchronizationContextPriority = value;
            }
        }
    }

    /// <summary>
    /// Gets or sets whether a Send on the dispatcher thread invokes the delegate directly rather than posting it.
    /// The default is true.
    /// </summary>
    /// <remarks>Changes are rejected once the preference has been read by the framework.</remarks>
    public static bool InlineDispatcherSynchronizationContextSend
    {
        get => _inlineDispatcherSynchronizationContextSend;
        set
        {
            lock (_lockObject)
            {
                ThrowIfSealed(nameof(InlineDispatcherSynchronizationContextSend));
                _inlineDispatcherSynchronizationContextSend = value;
            }
        }
    }

    /// <summary>Reads the reuse preference and seals the preferences.</summary>
    /// <returns>The reuse preference.</returns>
    internal static bool GetReuseDispatcherSynchronizationContextInstance()
    {
        Seal();
        return ReuseDispatcherSynchronizationContextInstance;
    }

    /// <summary>Reads the priority-flow preference and seals the preferences.</summary>
    /// <returns>The priority-flow preference.</returns>
    internal static bool GetFlowDispatcherSynchronizationContextPriority()
    {
        Seal();
        return FlowDispatcherSynchronizationContextPriority;
    }

    /// <summary>Reads the inline-send preference and seals the preferences.</summary>
    /// <returns>The inline-send preference.</returns>
    internal static bool GetInlineDispatcherSynchronizationContextSend()
    {
        Seal();
        return InlineDispatcherSynchronizationContextSend;
    }
}
