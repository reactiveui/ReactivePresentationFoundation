// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Describes a scroll notification and the value it requests.</summary>
public class ScrollEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ScrollEventArgs"/> class for the <see cref="ScrollBar.ScrollEvent"/> event.</summary>
    /// <param name="scrollEventType">The behavior that caused the scroll notification.</param>
    /// <param name="newValue">The value requested by the scroll notification.</param>
    public ScrollEventArgs(ScrollEventType scrollEventType, double newValue)
    {
        ScrollEventType = scrollEventType;
        NewValue = newValue;
        RoutedEvent = ScrollBar.ScrollEvent;
    }

    /// <summary>Gets the requested scroll value.</summary>
    public double NewValue { get; }

    /// <summary>Gets the behavior that caused the scroll notification.</summary>
    public ScrollEventType ScrollEventType { get; }
}
