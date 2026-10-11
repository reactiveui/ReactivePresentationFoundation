// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

#nullable disable annotations

/// <summary>Describes a DragDelta drag notification.</summary>
public class DragDeltaEventArgs : RoutedEventArgs
{
    /// <summary>The horizontal change during the drag.</summary>
    private readonly double _horizontalChange;

    /// <summary>The vertical change during the drag.</summary>
    private readonly double _verticalChange;

    /// <summary>Initializes a new instance of the <see cref="DragDeltaEventArgs"/> class.</summary>
    /// <param name="horizontalChange">The horizontalChange value.</param>
    /// <param name="verticalChange">The verticalChange value.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit payload getter metadata.")]
    public DragDeltaEventArgs(double horizontalChange, double verticalChange)
        : base(Thumb.DragDeltaEvent)
    {
        _horizontalChange = horizontalChange;
        _verticalChange = verticalChange;
    }

    /// <summary>Gets the horizontalChange value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public double HorizontalChange => _horizontalChange;

    /// <summary>Gets the verticalChange value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public double VerticalChange => _verticalChange;

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        DragDeltaEventHandler handler = (DragDeltaEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Handles a drag notification.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The drag notification.</param>
[SuppressMessage("Naming", "CA1711", Justification = "Preserves the WPF public drag delegate name.")]
public delegate void DragDeltaEventHandler(object sender, DragDeltaEventArgs e);
