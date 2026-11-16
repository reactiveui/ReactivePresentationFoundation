// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RetainedDrawingParitySample;

/// <summary>Retains one rounded rectangle so live gradient edits can be compared with an ordinary control.</summary>
public sealed class GradientDrawingSurface : FrameworkElement
{
    /// <summary>The deterministic drawing width.</summary>
    private const double SurfaceWidth = 360;

    /// <summary>The deterministic drawing height.</summary>
    private const double SurfaceHeight = 100;

    /// <summary>The rounded-rectangle radius.</summary>
    private const double CornerRadius = 14;

    /// <summary>The expected retained content bounds.</summary>
    private static readonly Rect ExpectedBounds = new(0, 0, SurfaceWidth, SurfaceHeight);

    /// <summary>The center hit-test probe.</summary>
    private static readonly Point CenterProbe = new(SurfaceWidth / 2, SurfaceHeight / 2);

    /// <summary>The rounded-corner rejection probe.</summary>
    private static readonly Point CornerProbe = new(0, 0);

    /// <summary>The retained visual identity.</summary>
    private readonly DrawingVisual _visual = new();

    /// <summary>The brush retained by the current drawing command.</summary>
    private LinearGradientBrush? _brush;

    /// <summary>Initializes a new instance of the <see cref="GradientDrawingSurface"/> class.</summary>
    public GradientDrawingSurface()
    {
        ClipToBounds = true;
        AddVisualChild(_visual);
    }

    /// <summary>Gets the current retained brush.</summary>
    public LinearGradientBrush? Brush => _brush;

    /// <summary>Gets the number of retained child visuals.</summary>
    protected override int VisualChildrenCount => 1;

    /// <summary>Publishes one drawing command that keeps the supplied brush identity live.</summary>
    /// <param name="brush">The shared gradient brush.</param>
    public void SetBrush(LinearGradientBrush brush)
    {
        ArgumentNullException.ThrowIfNull(brush);
        _brush = brush;
        using var drawing = _visual.RenderOpen();
        drawing.DrawRoundedRectangle(brush, null, new(0, 0, SurfaceWidth, SurfaceHeight), CornerRadius, CornerRadius);
    }

    /// <summary>Verifies retained identity, bounds, ancestry, brush sharing, and shape-aware hit testing.</summary>
    /// <param name="brush">The expected shared brush.</param>
    /// <returns>Whether the retained contract is intact.</returns>
    public bool Verify(LinearGradientBrush brush) =>
        ReferenceEquals(_brush, brush) &&
        VisualTreeHelper.GetChildrenCount(this) == 1 &&
        ReferenceEquals(VisualTreeHelper.GetChild(this, 0), _visual) &&
        ReferenceEquals(VisualTreeHelper.GetParent(_visual), this) &&
        _visual.ContentBounds == ExpectedBounds &&
        ReferenceEquals(VisualTreeHelper.HitTest(_visual, CenterProbe)?.VisualHit, _visual) &&
        VisualTreeHelper.HitTest(_visual, CornerProbe) is null;

    /// <summary>Returns the retained visual identity.</summary>
    /// <param name="index">The only valid index.</param>
    /// <returns>The retained drawing visual.</returns>
    protected override Visual GetVisualChild(int index) => index == 0 ? _visual : throw new ArgumentOutOfRangeException(nameof(index));

    /// <summary>Returns the deterministic sample size.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureOverride(Size availableSize) => new(SurfaceWidth, SurfaceHeight);

    /// <summary>Accepts the arranged size without rebuilding retained commands.</summary>
    /// <param name="finalSize">The arranged size.</param>
    /// <returns>The accepted size.</returns>
    protected override Size ArrangeOverride(Size finalSize) => finalSize;
}
