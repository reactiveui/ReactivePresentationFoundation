// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Describes a virtualized item container that is about to be cleaned up.</summary>
public class CleanUpVirtualizedItemEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="CleanUpVirtualizedItemEventArgs"/> class.</summary>
    /// <param name="value">The data item whose container is being cleaned up.</param>
    /// <param name="element">The container being cleaned up.</param>
    public CleanUpVirtualizedItemEventArgs(object value, UIElement element)
        : base(VirtualizingStackPanel.CleanUpVirtualizedItemEvent)
    {
        Value = value;
        UIElement = element;
    }

    /// <summary>Gets or sets whether the container should be kept instead of cleaned up.</summary>
    public bool Cancel { get; set; }

    /// <summary>Gets the container being cleaned up.</summary>
    public UIElement UIElement { get; }

    /// <summary>Gets the data item whose container is being cleaned up.</summary>
    public object Value { get; }
}
