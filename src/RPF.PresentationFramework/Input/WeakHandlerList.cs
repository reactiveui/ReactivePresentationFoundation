// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
namespace System.Windows.Input;

/// <summary>Holds handlers of an event weakly, so that an element that subscribes is not kept alive by the event; the subscriber keeps its handler alive.</summary>
/// <typeparam name="THandler">The type of the handler.</typeparam>
internal sealed class WeakHandlerList<THandler>
    where THandler : Delegate
{
    /// <summary>The weak references to the handlers.</summary>
    private readonly List<WeakReference<THandler>> _handlers = [];

    /// <summary>Adds a handler.</summary>
    /// <param name="handler">The handler.</param>
    internal void Add(THandler handler)
    {
        lock (_handlers)
        {
            _ = _handlers.RemoveAll(static reference => !reference.TryGetTarget(out _));
            _handlers.Add(new(handler));
        }
    }

    /// <summary>Removes a handler.</summary>
    /// <param name="handler">The handler.</param>
    internal void Remove(THandler handler)
    {
        lock (_handlers)
        {
            _ = _handlers.RemoveAll(reference => !reference.TryGetTarget(out var target) || target.Equals(handler));
        }
    }

    /// <summary>Gets the handlers that are still alive.</summary>
    /// <returns>A copy of the list of handlers, which the caller may call while handlers are added or removed.</returns>
    internal List<THandler> GetHandlers()
    {
        List<THandler> alive = [];
        lock (_handlers)
        {
            _ = _handlers.RemoveAll(static reference => !reference.TryGetTarget(out _));
            foreach (var reference in _handlers)
            {
                if (reference.TryGetTarget(out var handler))
                {
                    alive.Add(handler);
                }
            }
        }

        return alive;
    }
}
