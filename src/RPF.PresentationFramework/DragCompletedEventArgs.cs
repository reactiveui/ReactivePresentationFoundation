// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

#nullable disable annotations

/// <summary>Describes a DragCompleted drag notification.</summary>
public class DragCompletedEventArgs : RoutedEventArgs
{
    /// <summary>The total horizontal change during the drag.</summary>
    private readonly double _horizontalChange;

    /// <summary>The total vertical change during the drag.</summary>
    private readonly double _verticalChange;

    /// <summary>Whether the drag was canceled.</summary>
    private readonly bool _canceled;

    /// <summary>Initializes a new instance of the <see cref="DragCompletedEventArgs"/> class.</summary>
    /// <param name="horizontalChange">The horizontalChange value.</param>
    /// <param name="verticalChange">The verticalChange value.</param>
    /// <param name="canceled">The canceled value.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit payload getter metadata.")]
    public DragCompletedEventArgs(double horizontalChange, double verticalChange, bool canceled)
        : base(Thumb.DragCompletedEvent)
    {
        _horizontalChange = horizontalChange;
        _verticalChange = verticalChange;
        _canceled = canceled;
    }

    /// <summary>Gets the horizontalChange value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public double HorizontalChange => _horizontalChange;

    /// <summary>Gets the verticalChange value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public double VerticalChange => _verticalChange;

    /// <summary>Gets the canceled value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public bool Canceled => _canceled;

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        DragCompletedEventHandler handler = (DragCompletedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Handles a drag notification.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The drag notification.</param>
[SuppressMessage("Naming", "CA1711", Justification = "Preserves the WPF public drag delegate name.")]
public delegate void DragCompletedEventHandler(object sender, DragCompletedEventArgs e);
