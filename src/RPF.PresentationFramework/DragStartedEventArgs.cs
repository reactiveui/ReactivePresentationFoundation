// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

#nullable disable annotations

/// <summary>Describes a DragStarted drag notification.</summary>
public class DragStartedEventArgs : RoutedEventArgs
{
    /// <summary>The horizontal offset at the start of the drag.</summary>
    private readonly double _horizontalOffset;

    /// <summary>The vertical offset at the start of the drag.</summary>
    private readonly double _verticalOffset;

    /// <summary>Initializes a new instance of the <see cref="DragStartedEventArgs"/> class.</summary>
    /// <param name="horizontalOffset">The horizontalOffset value.</param>
    /// <param name="verticalOffset">The verticalOffset value.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit payload getter metadata.")]
    public DragStartedEventArgs(double horizontalOffset, double verticalOffset)
        : base(Thumb.DragStartedEvent)
    {
        _horizontalOffset = horizontalOffset;
        _verticalOffset = verticalOffset;
    }

    /// <summary>Gets the horizontalOffset value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public double HorizontalOffset => _horizontalOffset;

    /// <summary>Gets the verticalOffset value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public double VerticalOffset => _verticalOffset;

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        DragStartedEventHandler handler = (DragStartedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Handles a drag notification.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The drag notification.</param>
[SuppressMessage("Naming", "CA1711", Justification = "Preserves the WPF public drag delegate name.")]
public delegate void DragStartedEventHandler(object sender, DragStartedEventArgs e);
