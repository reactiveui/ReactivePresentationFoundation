// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

/// <summary>Describes a DragStarted drag notification.</summary>
public class DragStartedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DragStartedEventArgs"/> class.</summary>
    /// <param name="horizontalOffset">The horizontalOffset value.</param>
    /// <param name="verticalOffset">The verticalOffset value.</param>
    public DragStartedEventArgs(double horizontalOffset, double verticalOffset)
        : base(Thumb.DragStartedEvent)
    {
        HorizontalOffset = horizontalOffset;
        VerticalOffset = verticalOffset;
    }

    /// <summary>Gets the horizontalOffset value.</summary>
    public double HorizontalOffset { get; }

    /// <summary>Gets the verticalOffset value.</summary>
    public double VerticalOffset { get; }
}

/// <summary>Handles a drag notification.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The drag notification.</param>
[SuppressMessage("Naming", "CA1711", Justification = "Preserves the WPF public drag delegate name.")]
public delegate void DragStartedEventHandler(object sender, DragStartedEventArgs e);
