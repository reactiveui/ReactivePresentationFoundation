// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/Dispatcher.cs.
namespace System.Windows.Threading;

/// <summary>Provides the synchronization contexts installed while dispatcher work runs.</summary>
public sealed partial class Dispatcher
{
    /// <summary>The shared context used when the reuse compatibility switch is on.</summary>
    private DispatcherSynchronizationContext? _defaultSynchronizationContext;

    /// <summary>Gets the shared context that is reused when the reuse compatibility switch is on.</summary>
    internal DispatcherSynchronizationContext DefaultSynchronizationContext
        => LazyInitializer.EnsureInitialized(ref _defaultSynchronizationContext, () => new DispatcherSynchronizationContext(this));

    /// <summary>Gets whether a processing suppression scope is active.</summary>
    internal bool IsProcessingDisabled => Volatile.Read(ref _processingDisabledCount) > 0;

    /// <summary>Selects the context that is current while an operation of the given priority runs.</summary>
    /// <param name="priority">The priority of the running operation.</param>
    /// <returns>The shared context, or a new context that carries the operation priority or the normal priority.</returns>
    internal DispatcherSynchronizationContext CreateOperationSynchronizationContext(DispatcherPriority priority)
    {
        if (BaseCompatibilityPreferences.GetReuseDispatcherSynchronizationContextInstance())
        {
            return DefaultSynchronizationContext;
        }

        return new(this, BaseCompatibilityPreferences.GetFlowDispatcherSynchronizationContextPriority() ? priority : DispatcherPriority.Normal);
    }

    /// <summary>Installs the operation context and returns the context to restore.</summary>
    /// <param name="priority">The priority of the running operation.</param>
    /// <returns>The previous context.</returns>
    internal SynchronizationContext? EnterOperationSynchronizationContext(DispatcherPriority priority)
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(CreateOperationSynchronizationContext(priority));
        return previous;
    }
}
