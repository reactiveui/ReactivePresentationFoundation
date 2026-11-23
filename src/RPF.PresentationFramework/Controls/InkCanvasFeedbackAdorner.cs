// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/InkCanvasFeedbackAdorner.cs.
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Draws the dashed frame that follows the pointer while a selection is moved or resized.</summary>
internal sealed class InkCanvasFeedbackAdorner : Adorner
{
    /// <summary>The side of the corner handles of the selection adorner, which the frame leaves room for.</summary>
    private const double CornerResizeHandleSize = 8;

    /// <summary>The distance between the selection and its frame.</summary>
    private const double BorderMargin = 8;

    /// <summary>The divisor that yields the middle of an extent.</summary>
    private const double HalvingDivisor = 2;

    /// <summary>The distance between the selection and the edge of the adorner.</summary>
    private const double FrameOffset = BorderMargin + (CornerResizeHandleSize / HalvingDivisor);

    /// <summary>The thickness of the frame.</summary>
    private const double FrameThickness = 1;

    /// <summary>The length of a dash of the frame.</summary>
    private const double DashLength = 4.5;

    /// <summary>The offset into the dash pattern of the frame.</summary>
    private const double DashOffset = 2.25;

    /// <summary>The distance at which two offsets are the same.</summary>
    private const double Epsilon = 0.0000001;

    /// <summary>The pen of the dashed frame.</summary>
    private static readonly Pen FramePen = InkCanvasSelectionGeometry.Frozen(new Pen(Brushes.Black, FrameThickness)
    {
        DashStyle = InkCanvasSelectionGeometry.Frozen(new DashStyle(InkCanvasSelectionGeometry.Frozen(new DoubleCollection { DashLength, DashLength }), DashOffset)),
        DashCap = PenLineCap.Flat,
    });

    /// <summary>The size of the frame including the room for the handles.</summary>
    private Size _frameSize;

    /// <summary>The bounds that were last set.</summary>
    private Rect _previousRect = Rect.Empty;

    /// <summary>The horizontal offset of the adorner.</summary>
    private double _offsetX;

    /// <summary>The vertical offset of the adorner.</summary>
    private double _offsetY;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasFeedbackAdorner"/> class.</summary>
    /// <param name="inkCanvas">The ink canvas.</param>
    internal InkCanvasFeedbackAdorner(InkCanvas inkCanvas)
        : base(inkCanvas.InnerCanvas)
    {
    }

    /// <summary>Places the adorner at the offset of the frame.</summary>
    /// <param name="transform">The transform that the layer supplies.</param>
    /// <returns>The transform that includes the offset.</returns>
    public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        ArgumentNullException.ThrowIfNull(transform);
        VerifyAccess();
        var group = new GeneralTransformGroup();
        group.Children.Add(transform);
        if (Math.Abs(_offsetX) > Epsilon || Math.Abs(_offsetY) > Epsilon)
        {
            group.Children.Add(new TranslateTransform(_offsetX, _offsetY));
        }

        return group;
    }

    /// <summary>Sets the bounds of the selection that the frame is drawn around.</summary>
    /// <param name="rect">The bounds, or <see cref="Rect.Empty"/> to draw nothing.</param>
    internal void UpdateBounds(Rect rect)
    {
        VerifyAccess();
        if (rect == _previousRect)
        {
            return;
        }

        Size newSize = default;
        double offsetX = 0;
        double offsetY = 0;
        if (!rect.IsEmpty)
        {
            var adornerRect = Rect.Inflate(rect, FrameOffset, FrameOffset);
            newSize = new(adornerRect.Width, adornerRect.Height);
            offsetX = adornerRect.Left;
            offsetY = adornerRect.Top;
        }

        var invalidArrange = _frameSize != newSize;
        _frameSize = newSize;
        if (Math.Abs(_offsetX - offsetX) > Epsilon || Math.Abs(_offsetY - offsetY) > Epsilon)
        {
            _offsetX = offsetX;
            _offsetY = offsetY;
            invalidArrange = true;
        }

        _previousRect = rect;
        if (!invalidArrange)
        {
            return;
        }

        InvalidateMeasure();
        InvalidateVisual();
        (VisualTreeHelper.GetParent(this) as UIElement)?.InvalidateArrange();
    }

    /// <summary>Reports the size of the frame.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The frame size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        VerifyAccess();
        return _frameSize;
    }

    /// <summary>Draws the dashed frame.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (_frameSize.IsEmpty || _frameSize == default)
        {
            return;
        }

        drawingContext.DrawRectangle(
            null,
            FramePen,
            new(CornerResizeHandleSize / HalvingDivisor, CornerResizeHandleSize / HalvingDivisor, _frameSize.Width - CornerResizeHandleSize, _frameSize.Height - CornerResizeHandleSize));
    }
}
