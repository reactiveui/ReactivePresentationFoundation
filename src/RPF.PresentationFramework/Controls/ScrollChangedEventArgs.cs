// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides the changes in scrolling state.</summary>
public class ScrollChangedEventArgs : RoutedEventArgs
{
    /// <summary>The current offset.</summary>
    private readonly Vector _offset;

    /// <summary>The offset change.</summary>
    private readonly Vector _offsetChange;

    /// <summary>The current extent.</summary>
    private readonly Size _extent;

    /// <summary>The extent change.</summary>
    private readonly Vector _extentChange;

    /// <summary>The current viewport.</summary>
    private readonly Size _viewport;

    /// <summary>The viewport change.</summary>
    private readonly Vector _viewportChange;

    /// <summary>Initializes a new instance of the <see cref="ScrollChangedEventArgs"/> class.</summary>
    /// <param name="offset">The current offset.</param>
    /// <param name="offsetChange">The offset change.</param>
    /// <param name="extent">The current extent.</param>
    /// <param name="extentChange">The extent change.</param>
    /// <param name="viewport">The current viewport.</param>
    /// <param name="viewportChange">The viewport change.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit payload getter metadata.")]
    internal ScrollChangedEventArgs(Vector offset, Vector offsetChange, Size extent, Vector extentChange, Size viewport, Vector viewportChange)
    {
        _offset = offset;
        _offsetChange = offsetChange;
        _extent = extent;
        _extentChange = extentChange;
        _viewport = viewport;
        _viewportChange = viewportChange;
    }

    /// <summary>Gets the horizontal offset.</summary>
    public double HorizontalOffset => _offset.X;

    /// <summary>Gets the vertical offset.</summary>
    public double VerticalOffset => _offset.Y;

    /// <summary>Gets the horizontal offset change.</summary>
    public double HorizontalChange => _offsetChange.X;

    /// <summary>Gets the vertical offset change.</summary>
    public double VerticalChange => _offsetChange.Y;

    /// <summary>Gets the viewport width.</summary>
    public double ViewportWidth => _viewport.Width;

    /// <summary>Gets the viewport height.</summary>
    public double ViewportHeight => _viewport.Height;

    /// <summary>Gets the viewport width change.</summary>
    public double ViewportWidthChange => _viewportChange.X;

    /// <summary>Gets the viewport height change.</summary>
    public double ViewportHeightChange => _viewportChange.Y;

    /// <summary>Gets the extent width.</summary>
    public double ExtentWidth => _extent.Width;

    /// <summary>Gets the extent height.</summary>
    public double ExtentHeight => _extent.Height;

    /// <summary>Gets the extent width change.</summary>
    public double ExtentWidthChange => _extentChange.X;

    /// <summary>Gets the extent height change.</summary>
    public double ExtentHeightChange => _extentChange.Y;

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (ScrollChangedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
