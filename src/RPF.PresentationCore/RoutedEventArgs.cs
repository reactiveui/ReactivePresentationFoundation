// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides routed event args behavior.</summary>
public class RoutedEventArgs : EventArgs
{
    /// <inheritdoc/>
    public RoutedEventArgs()
        : this(null)
    {
    }

    /// <inheritdoc/>
    /// <param name="routedEvent">The routedEvent value.</param>
    public RoutedEventArgs(RoutedEvent? routedEvent)
    {
        RoutedEvent = routedEvent;
    }

    /// <summary>Gets or sets the routed event.</summary>
    public RoutedEvent? RoutedEvent { get; set; }

    /// <summary>Gets or sets the source.</summary>
    public object? Source { get; set; }

    /// <summary>Gets or sets the handled.</summary>
    public bool Handled { get; set; }
}
