// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Stores reference-counted unique event handlers for bitmap notifications.</summary>
/// <typeparam name="THandler">The event delegate type.</typeparam>
internal sealed class BitmapEventHandlers<THandler>
    where THandler : Delegate
{
    /// <summary>Reference counts for registered delegates.</summary>
    private readonly Dictionary<THandler, int> _handlers = [];

    /// <summary>Adds one registration for a handler.</summary>
    /// <param name="handler">The handler.</param>
    internal void Add(THandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _ = _handlers.TryGetValue(handler, out int count);
        _handlers[handler] = count + 1;
    }

    /// <summary>Removes one registration for a handler.</summary>
    /// <param name="handler">The handler.</param>
    internal void Remove(THandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!_handlers.TryGetValue(handler, out int count))
        {
            return;
        }

        if (count == 1)
        {
            _ = _handlers.Remove(handler);
        }
        else
        {
            _handlers[handler] = count - 1;
        }
    }

    /// <summary>Snapshots unique handlers so subscriptions may change during notification.</summary>
    /// <returns>The current handlers.</returns>
    internal THandler[] Snapshot() => [.. _handlers.Keys];

    /// <summary>Copies registrations independently for a bitmap clone.</summary>
    /// <returns>The copied registrations.</returns>
    internal BitmapEventHandlers<THandler> Clone()
    {
        var result = new BitmapEventHandlers<THandler>();
        foreach (var pair in _handlers)
        {
            result._handlers.Add(pair.Key, pair.Value);
        }

        return result;
    }
}
