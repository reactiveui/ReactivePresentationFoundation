// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Threading;

namespace System.Windows.Diagnostics;

/// <summary>Provides diagnostic access to visual tree changes and to the XAML source of objects.</summary>
public static class VisualDiagnostics
{
    /// <summary>Synchronizes access to the diagnostic state.</summary>
    private static readonly Lock SyncRoot = new();

    /// <summary>Stores the subscribers to the visual tree change event.</summary>
    private static EventHandler<VisualTreeChangeEventArgs>? _visualTreeChanged;

    /// <summary>Reports whether visual tree changes are raised.</summary>
    private static bool _isVisualTreeChangedEnabled;

    /// <summary>Occurs when a visual tree changes while notifications are enabled. Visual tree changes are not reported yet, so the event is never raised.</summary>
    public static event EventHandler<VisualTreeChangeEventArgs>? VisualTreeChanged
    {
        add
        {
            lock (SyncRoot)
            {
                _visualTreeChanged += value;
            }
        }

        remove
        {
            lock (SyncRoot)
            {
                _visualTreeChanged -= value;
            }
        }
    }

    /// <summary>Starts raising the visual tree change event.</summary>
    public static void EnableVisualTreeChanged()
    {
        lock (SyncRoot)
        {
            _isVisualTreeChangedEnabled = true;
        }
    }

    /// <summary>Stops raising the visual tree change event.</summary>
    public static void DisableVisualTreeChanged()
    {
        lock (SyncRoot)
        {
            _isVisualTreeChangedEnabled = false;
        }
    }

    /// <summary>Gets the XAML source of an object. Objects are not tracked to a XAML source on this platform, so the result is always null.</summary>
    /// <param name="obj">The object to find the source of.</param>
    /// <returns>Always null.</returns>
    public static XamlSourceInfo? GetXamlSourceInfo(object obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return null;
    }

    /// <summary>Raises the visual tree change event when notifications are enabled.</summary>
    /// <param name="parent">The parent object.</param>
    /// <param name="child">The child object.</param>
    /// <param name="childIndex">The child's index.</param>
    /// <param name="changeType">The change kind.</param>
    internal static void RaiseVisualTreeChanged(DependencyObject parent, DependencyObject child, int childIndex, VisualTreeChangeType changeType)
    {
        EventHandler<VisualTreeChangeEventArgs>? handler;
        lock (SyncRoot)
        {
            if (!_isVisualTreeChangedEnabled)
            {
                return;
            }

            handler = _visualTreeChanged;
        }

        handler?.Invoke(null, new VisualTreeChangeEventArgs(parent, child, childIndex, changeType));
    }
}
