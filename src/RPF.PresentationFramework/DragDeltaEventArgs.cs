// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

/// <summary>Describes a DragDelta drag notification.</summary>
public class DragDeltaEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DragDeltaEventArgs"/> class.</summary>
    /// <param name="horizontalChange">The horizontalChange value.</param>
    /// <param name="verticalChange">The verticalChange value.</param>
    public DragDeltaEventArgs(double horizontalChange, double verticalChange)
        : base(Thumb.DragDeltaEvent)
    {
        HorizontalChange = horizontalChange;
        VerticalChange = verticalChange;
    }

    /// <summary>Gets the horizontalChange value.</summary>
    public double HorizontalChange { get; }

    /// <summary>Gets the verticalChange value.</summary>
    public double VerticalChange { get; }
}

/// <summary>Handles a drag notification.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The drag notification.</param>
[SuppressMessage("Naming", "CA1711", Justification = "Preserves the WPF public drag delegate name.")]
public delegate void DragDeltaEventHandler(object sender, DragDeltaEventArgs e);
