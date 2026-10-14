// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

/// <summary>Describes a DragCompleted drag notification.</summary>
public class DragCompletedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DragCompletedEventArgs"/> class.</summary>
    /// <param name="horizontalChange">The horizontalChange value.</param>
    /// <param name="verticalChange">The verticalChange value.</param>
    /// <param name="canceled">The canceled value.</param>
    public DragCompletedEventArgs(double horizontalChange, double verticalChange, bool canceled)
        : base(Thumb.DragCompletedEvent)
    {
        HorizontalChange = horizontalChange;
        VerticalChange = verticalChange;
        Canceled = canceled;
    }

    /// <summary>Gets the horizontalChange value.</summary>
    public double HorizontalChange { get; }

    /// <summary>Gets the verticalChange value.</summary>
    public double VerticalChange { get; }

    /// <summary>Gets the canceled value.</summary>
    public bool Canceled { get; }
}

/// <summary>Handles a drag notification.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The drag notification.</param>
[SuppressMessage("Naming", "CA1711", Justification = "Preserves the WPF public drag delegate name.")]
public delegate void DragCompletedEventHandler(object sender, DragCompletedEventArgs e);
