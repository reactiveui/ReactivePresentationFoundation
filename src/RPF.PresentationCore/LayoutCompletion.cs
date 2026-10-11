// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Coordinates one-shot detached layout with successful outer arrangement passes.</summary>
internal static class LayoutCompletion
{
    /// <summary>Stores owner-thread layout state without extending dispatcher lifetime.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Threading.Dispatcher, State> States = new();

    /// <summary>Registers a pending layout callback.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <param name="callback">The one-shot listener.</param>
    internal static void Add(Threading.Dispatcher dispatcher, Action callback) => States.GetOrCreateValue(dispatcher).Listeners.Add(callback);

    /// <summary>Observes layout without retaining a long-lived callback or its closure.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <param name="callback">The callback retained by its observer.</param>
    internal static void AddWeak(Threading.Dispatcher dispatcher, Action callback)
    {
        var listeners = States.GetOrCreateValue(dispatcher).WeakListeners;
        _ = listeners.RemoveAll(static listener => !listener.TryGetTarget(out _));
        listeners.Add(new(callback));
    }

    /// <summary>Removes a weak layout observation and any expired observations.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <param name="callback">The observer's callback.</param>
    internal static void RemoveWeak(Threading.Dispatcher dispatcher, Action callback)
    {
        if (!States.TryGetValue(dispatcher, out var state))
        {
            return;
        }

        _ = state.WeakListeners.RemoveAll(listener => !listener.TryGetTarget(out var target) || target == callback);
    }

    /// <summary>Removes a pending layout callback.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <param name="callback">The listener.</param>
    internal static void Remove(Threading.Dispatcher dispatcher, Action callback)
    {
        if (!States.TryGetValue(dispatcher, out var state))
        {
            return;
        }

        _ = state.Listeners.Remove(callback);
    }

    /// <summary>Enters an actual arrangement pass.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    internal static void Enter(Threading.Dispatcher dispatcher) => States.GetOrCreateValue(dispatcher).Depth++;

    /// <summary>Publishes successful outermost completion without recursive notification.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <param name="completed">Whether arrangement completed successfully.</param>
    internal static void Exit(Threading.Dispatcher dispatcher, bool completed)
    {
        var state = States.GetOrCreateValue(dispatcher);
        state.Depth--;
        if (state.Depth != 0 || !completed || state.Notifying || (state.Listeners.Count == 0 && state.WeakListeners.Count == 0))
        {
            return;
        }

        state.Notifying = true;
        try
        {
            var weakListeners = state.WeakListeners.ToArray();
            foreach (var callback in state.Listeners.ToArray())
            {
                callback();
            }

            foreach (var listener in weakListeners)
            {
                if (listener.TryGetTarget(out var callback))
                {
                    callback();
                }
                else
                {
                    _ = state.WeakListeners.Remove(listener);
                }
            }
        }
        finally
        {
            state.Notifying = false;
        }
    }

    /// <summary>Holds dispatcher-affine state.</summary>
    private sealed class State
    {
        /// <summary>Gets pending listeners.</summary>
        internal List<Action> Listeners { get; } = new();

        /// <summary>Gets weak observations whose owners retain the delegates.</summary>
        internal List<WeakReference<Action>> WeakListeners { get; } = new();

        /// <summary>Gets or sets the actual arrangement nesting.</summary>
        internal int Depth { get; set; }

        /// <summary>Gets or sets whether notifications are being published.</summary>
        internal bool Notifying { get; set; }
    }
}
