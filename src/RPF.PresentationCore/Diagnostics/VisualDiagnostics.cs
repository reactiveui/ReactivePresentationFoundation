// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Diagnostics/VisualDiagnostics.cs.
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace System.Windows.Diagnostics;

/// <summary>Provides diagnostic access to visual tree changes and to the XAML source of objects.</summary>
public static class VisualDiagnostics
{
    /// <summary>The name of the application switch that allows changes to the visual tree while the change event is raised.</summary>
    private const string AllowChangesSwitchName = "Switch.System.Windows.Diagnostics.AllowChangesDuringVisualTreeChanged";

    /// <summary>The name of the event, as the messages of WPF call it.</summary>
    private const string EventName = "VisualTreeChanged";

    /// <summary>Stores the subscribers to the visual tree change event.</summary>
    private static EventHandler<VisualTreeChangeEventArgs>? _visualTreeChanged;

    /// <summary>Reports whether visual tree changes are raised. Read without a lock on every change of a visual tree.</summary>
    private static volatile bool _isVisualTreeChangedEnabled;

    /// <summary>Reports whether the event has subscribers, which makes changes of the visual tree during the event an error.</summary>
    private static volatile bool _hasVisualTreeChangedListeners;

    /// <summary>Reports whether this thread is inside a visual tree change notification.</summary>
    [ThreadStatic]
    private static bool _isVisualTreeChangedInProgress;

    /// <summary>Occurs when a visual tree changes while notifications are enabled, for any visual regardless of whether it is connected to a root; subscribers filter.</summary>
    public static event EventHandler<VisualTreeChangeEventArgs>? VisualTreeChanged
    {
        add
        {
            _visualTreeChanged += value;
            _hasVisualTreeChangedListeners = true;
        }

        remove => _visualTreeChanged -= value;
    }

    /// <summary>Starts raising the visual tree change event.</summary>
    public static void EnableVisualTreeChanged() => _isVisualTreeChangedEnabled = true;

    /// <summary>Stops raising the visual tree change event.</summary>
    public static void DisableVisualTreeChanged() => _isVisualTreeChangedEnabled = false;

    /// <summary>Gets the XAML source of an object. Objects are not tracked to a XAML source on this platform, so the result is always null.</summary>
    /// <param name="obj">The object to find the source of.</param>
    /// <returns>Always null.</returns>
    public static XamlSourceInfo? GetXamlSourceInfo(object obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return null;
    }

    /// <summary>Raises the visual tree change event for a child that was added to or removed from a parent, when notifications are enabled.</summary>
    /// <param name="parent">The parent object.</param>
    /// <param name="child">The child object.</param>
    /// <param name="isAdded">Whether the child was added; otherwise it was removed.</param>
    internal static void OnVisualChildChanged(DependencyObject parent, DependencyObject child, bool isAdded)
    {
        var handler = _visualTreeChanged;
        if (handler is null || !_isVisualTreeChangedEnabled)
        {
            return;
        }

        // The index of a removed child cannot be told reliably, so it is reported as -1, as WPF does.
        var index = isAdded ? GetChildIndex(parent, child) : -1;
        var args = new VisualTreeChangeEventArgs(parent, child, index, isAdded ? VisualTreeChangeType.Add : VisualTreeChangeType.Remove);
        var saved = _isVisualTreeChangedInProgress;
        try
        {
            _isVisualTreeChangedInProgress = true;
            handler(null, args);
        }
        finally
        {
            _isVisualTreeChangedInProgress = saved;
        }
    }

    /// <summary>Rejects a change of a visual tree made while the change event is raised, unless the application allows it with a switch.</summary>
    internal static void VerifyVisualTreeChange()
    {
        // The common case, no subscriber, is a single flag test.
        if (!_hasVisualTreeChangedListeners || !_isVisualTreeChangedInProgress)
        {
            return;
        }

        if (AppContext.TryGetSwitch(AllowChangesSwitchName, out var allowed) && allowed)
        {
            return;
        }

        throw new InvalidOperationException($"The visual tree has been changed during a '{EventName}' event.");
    }

    /// <summary>Finds the position of a child among the visual children of a parent.</summary>
    /// <param name="parent">The parent object.</param>
    /// <param name="child">The child object.</param>
    /// <returns>The index, or -1 when the child is not found.</returns>
    private static int GetChildIndex(DependencyObject parent, DependencyObject child)
    {
        var count = parent is Visual or Visual3D ? VisualTreeHelper.GetChildrenCount(parent) : 0;
        for (var index = 0; index < count; index++)
        {
            if (ReferenceEquals(VisualTreeHelper.GetChild(parent, index), child))
            {
                return index;
            }
        }

        return -1;
    }
}
