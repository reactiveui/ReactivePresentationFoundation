// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkElement.cs.
using System.Windows.Media;

namespace System.Windows;

/// <content>The LayoutTransform branches of the measure, arrange and clip passes.</content>
public partial class FrameworkElement
{
    /// <summary>The snapshot of the layout transform taken at the last measure, or null when the transform is the identity.</summary>
    private LayoutTransformData? _layoutTransformData;

    /// <summary>The scale a layout parent applies to this element and its offset, or null.</summary>
    private Vector? _parentContentScale;

    /// <summary>Gets the matrix that maps the arranged local space into the layout space: the mirror, the layout transform and the shift to the bounding box.</summary>
    /// <returns>The matrix, or the identity when neither mirroring nor a layout transform applies.</returns>
    internal override Matrix GetLayoutTransformMatrix()
    {
        var matrix = UpdateMirrorState() ?? Matrix.Identity;
        if (_layoutTransformData is not { } data)
        {
            return matrix;
        }

        matrix *= data.Matrix;
        var transformed = Rect.Transform(new(GetInkSizeLimitedByMaximum()), data.Matrix);
        matrix.Translate(-transformed.X, -transformed.Y);
        return matrix;
    }

    /// <summary>Gets the matrix a layout parent applies to this element and its offset after layout.</summary>
    /// <returns>The scale set by the parent, or the identity.</returns>
    internal override Matrix GetParentContentMatrix() => _parentContentScale is { } scale ? new(scale.X, 0, 0, scale.Y, 0, 0) : Matrix.Identity;

    /// <summary>Sets the scale a layout parent applies to this element and its offset after layout, which a Viewbox does with its child.</summary>
    /// <param name="scaleX">The horizontal scale.</param>
    /// <param name="scaleY">The vertical scale.</param>
    internal void SetParentContentScale(double scaleX, double scaleY)
    {
        Vector? scale = LayoutTransformMath.AreClose(scaleX, 1) && LayoutTransformMath.AreClose(scaleY, 1) ? null : new(scaleX, scaleY);
        if (Equals(_parentContentScale, scale))
        {
            return;
        }

        _parentContentScale = scale;
        InvalidateArrange();
    }

    /// <summary>Transforms the size of a rectangle at the origin and returns the size of the bounding box.</summary>
    /// <param name="size">The local size.</param>
    /// <param name="matrix">The transform.</param>
    /// <returns>The size of the transformed bounding box.</returns>
    private static Size TransformSize(Size size, Matrix matrix)
    {
        var bounds = Rect.Transform(new(0, 0, size.Width, size.Height), matrix);
        return new(bounds.Width, bounds.Height);
    }

    /// <summary>Creates a frozen transform for a matrix.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>The frozen transform.</returns>
    private static MatrixTransform FreezeMatrix(Matrix matrix)
    {
        var transform = new MatrixTransform(matrix);
        transform.Freeze();
        return transform;
    }

    /// <summary>Repeats the measure-time search for the best fitting local rectangle for a size, which implements Stretch under a layout transform.</summary>
    /// <param name="data">The layout transform snapshot.</param>
    /// <param name="arrangeSize">The size in the layout slot space.</param>
    /// <param name="needsClip">Set to true when the result is smaller than the desired size and layout has to clip.</param>
    /// <returns>The local size to arrange at.</returns>
    private static Size FitUntransformedSize(LayoutTransformData data, Size arrangeSize, ref bool needsClip)
    {
        var potential = LayoutTransformMath.FindMaximalAreaLocalSpaceRect(data.Matrix, arrangeSize);
        var unclipped = data.UntransformedDesiredSize;
        var result = potential;

        // Only use the maximal area rectangle if both dimensions are not smaller than the desired size.
        if (!LayoutTransformMath.IsZero(potential.Width) && !LayoutTransformMath.IsZero(potential.Height) &&
            (LayoutTransformMath.FixedLessThan(potential.Width, unclipped.Width) || LayoutTransformMath.FixedLessThan(potential.Height, unclipped.Height)))
        {
            result = unclipped;
        }

        // A smaller local rectangle is extended to the desired size and clipped later.
        if (LayoutTransformMath.LessThan(result.Width, unclipped.Width))
        {
            needsClip = true;
            result.Width = unclipped.Width;
        }

        if (LayoutTransformMath.LessThan(result.Height, unclipped.Height))
        {
            needsClip = true;
            result.Height = unclipped.Height;
        }

        return result;
    }

    /// <summary>Creates the clip of the layout slot of an element with a layout transform, optionally intersected with the local clip.</summary>
    /// <param name="slotRect">The slot rectangle in the transformed bounding box space.</param>
    /// <param name="layoutMatrix">The layout transform.</param>
    /// <param name="localRect">The local clip rectangle, or null when only the slot clips.</param>
    /// <param name="mirror">The mirror matrix of the element, if it is mirrored.</param>
    /// <returns>The clip geometry in the local space of the element.</returns>
    private static Geometry CreateSlotClip(Rect slotRect, Matrix layoutMatrix, Rect? localRect, Matrix? mirror)
    {
        var slotClip = new RectangleGeometry(slotRect);
        if (layoutMatrix.HasInverse)
        {
            layoutMatrix.Invert();
            slotClip.Transform = FreezeMatrix(layoutMatrix);
        }

        if (localRect is { } local)
        {
            var combined = Geometry.Combine(new RectangleGeometry(local), slotClip, GeometryCombineMode.Intersect, null);
            combined.Transform = mirror is { } combinedMirror ? FreezeMatrix(combinedMirror) : null;
            return combined;
        }

        if (mirror is { } slotMirror)
        {
            slotClip.Transform = FreezeMatrix(slotClip.Transform is { } existing ? existing.Value * slotMirror : slotMirror);
        }

        return slotClip;
    }

    /// <summary>Creates a rectangle geometry that carries the mirror transform of the element when it has one.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="mirror">The mirror matrix of the element, if it is mirrored.</param>
    /// <returns>The geometry.</returns>
    private static RectangleGeometry CreateMirroredRectangle(Rect rect, Matrix? mirror)
    {
        var geometry = new RectangleGeometry(rect);
        if (mirror is { } mirrorMatrix)
        {
            geometry.Transform = FreezeMatrix(mirrorMatrix);
        }

        return geometry;
    }

    /// <summary>Takes the snapshot of the layout transform that measure and arrange use, as WPF does to survive animated transforms.</summary>
    /// <returns>The snapshot, or null when the layout transform is the identity.</returns>
    private LayoutTransformData? UpdateLayoutTransformData()
    {
        if (LayoutTransform?.Value is not { IsIdentity: false } matrix)
        {
            _layoutTransformData = null;
            return null;
        }

        var data = _layoutTransformData ??= new();
        data.Matrix = matrix;
        data.UntransformedDesiredSize = default;
        data.TransformedUnroundedDesiredSize = default;
        return data;
    }

    /// <summary>Gets the render size limited by the maximum size, in local coordinates.</summary>
    /// <returns>The limited size.</returns>
    private Size GetInkSizeLimitedByMaximum()
    {
        var rounder = GetLayoutRounder();
        GetEffectiveDimensionBounds(out _, out var maximumWidth, out _, out var maximumHeight);
        var ink = RenderSize;
        return ink.IsEmpty ? ink : new(Math.Min(ink.Width, rounder.RoundX(maximumWidth)), Math.Min(ink.Height, rounder.RoundY(maximumHeight)));
    }

    /// <summary>Measures an element with a layout transform at the largest local rectangle that fits after the transform.</summary>
    /// <param name="availableSize">The available layout space.</param>
    /// <param name="data">The layout transform snapshot.</param>
    /// <returns>The desired size in the layout slot space.</returns>
    private Size MeasureTransformedLayout(Size availableSize, LayoutTransformData data)
    {
        var rounder = GetLayoutRounder();
        var marginExtent = rounder.GetMarginExtent(Margin);
        GetEffectiveDimensionBounds(out var minimumWidth, out var maximumWidth, out var minimumHeight, out var maximumHeight);
        maximumWidth = rounder.RoundX(maximumWidth);
        maximumHeight = rounder.RoundY(maximumHeight);
        minimumWidth = rounder.RoundX(minimumWidth);
        minimumHeight = rounder.RoundY(minimumHeight);

        // Find the maximal area rectangle in local space that fits, after the transform, in the measure constraint.
        var local = LayoutTransformMath.FindMaximalAreaLocalSpaceRect(
            data.Matrix,
            new(Math.Max(availableSize.Width - marginExtent.X, 0), Math.Max(availableSize.Height - marginExtent.Y, 0)));
        local = new(Math.Max(minimumWidth, Math.Min(local.Width, maximumWidth)), Math.Max(minimumHeight, Math.Min(local.Height, maximumHeight)));
        var measured = MeasureCore(rounder.RoundSize(local));
        var desired = new Size(Math.Max(measured.Width, minimumWidth), Math.Max(measured.Height, minimumHeight));

        // Keep the unclipped, untransformed size for the arrange pass.
        data.UntransformedDesiredSize = desired;
        _unclippedDesiredSize = TransformSize(desired, data.Matrix);

        // The user-specified maximum clips the content from here on.
        var clipped = false;
        desired = new(ClipDimension(desired.Width, maximumWidth, ref clipped), ClipDimension(desired.Height, maximumHeight, ref clipped));
        desired = TransformSize(desired, data.Matrix);
        var width = ClipDimension(desired.Width + marginExtent.X, availableSize.Width, ref clipped);
        var height = ClipDimension(desired.Height + marginExtent.Y, availableSize.Height, ref clipped);
        data.TransformedUnroundedDesiredSize = new(Math.Max(0, width), Math.Max(0, height));
        width = rounder.RoundX(width);
        height = rounder.RoundY(height);

        // The unclipped desired size is derived from the desired size later when nothing clipped it.
        _unclippedDesiredSizeFollowsDesiredSize = !clipped && width >= 0 && height >= 0;
        return new(Math.Max(0, width), Math.Max(0, height));
    }

    /// <summary>Computes the local size an element with a layout transform is arranged at, before ArrangeOverride.</summary>
    /// <param name="finalRect">The allocated layout rectangle.</param>
    /// <param name="data">The layout transform snapshot.</param>
    /// <returns>The rectangle the arrange of the element starts with: the slot origin and the local size.</returns>
    private Rect ArrangeTransformedLayout(Rect finalRect, LayoutTransformData data)
    {
        var rounder = GetLayoutRounder();
        var marginExtent = rounder.GetMarginExtent(Margin);
        var needsClip = false;
        _constraintLayoutClip = null;
        var arrangeSize = new Size(Math.Max(0, finalRect.Width - marginExtent.X), Math.Max(0, finalRect.Height - marginExtent.Y));
        var unclipped = GetTransformedUnclippedSize(data, rounder, marginExtent);
        needsClip |= LayoutTransformMath.LessThan(arrangeSize.Width, unclipped.Width) || LayoutTransformMath.LessThan(arrangeSize.Height, unclipped.Height);
        arrangeSize = new(Math.Max(arrangeSize.Width, unclipped.Width), Math.Max(arrangeSize.Height, unclipped.Height));

        // Alignment Stretch arranges at the slot size minus margins, anything else at the unclipped desired size.
        arrangeSize = new(
            HorizontalAlignment == HorizontalAlignment.Stretch ? arrangeSize.Width : unclipped.Width,
            VerticalAlignment == VerticalAlignment.Stretch ? arrangeSize.Height : unclipped.Height);
        arrangeSize = FitUntransformedSize(data, arrangeSize, ref needsClip);
        GetEffectiveDimensionBounds(out _, out var maximumWidth, out _, out var maximumHeight);
        maximumWidth = rounder.RoundX(maximumWidth);
        maximumHeight = rounder.RoundY(maximumHeight);
        _arrangeMaximumSize = new(maximumWidth, maximumHeight);

        // Clipping by the maximum limits the stretch; the untransformed desired size always wins over the maximum.
        var effectiveWidth = Math.Max(data.UntransformedDesiredSize.Width, maximumWidth);
        var effectiveHeight = Math.Max(data.UntransformedDesiredSize.Height, maximumHeight);
        needsClip |= LayoutTransformMath.LessThan(effectiveWidth, arrangeSize.Width) || LayoutTransformMath.LessThan(effectiveHeight, arrangeSize.Height);
        _needsLayoutClip = needsClip;
        arrangeSize = rounder.RoundSize(new(Math.Min(arrangeSize.Width, effectiveWidth), Math.Min(arrangeSize.Height, effectiveHeight)));
        return new(finalRect.X, finalRect.Y, arrangeSize.Width, arrangeSize.Height);
    }

    /// <summary>Gets the transformed size the element would need without clipping, as the arrange pass compares it with the slot.</summary>
    /// <param name="data">The layout transform snapshot.</param>
    /// <param name="rounder">The rounder of this element.</param>
    /// <param name="marginExtent">The rounded margin extent.</param>
    /// <returns>The transformed unclipped desired size minus the margins.</returns>
    private Size GetTransformedUnclippedSize(LayoutTransformData data, LayoutRounder rounder, Vector marginExtent)
    {
        if (!_unclippedDesiredSizeFollowsDesiredSize)
        {
            return _unclippedDesiredSize;
        }

        var unclipped = new Size(Math.Max(0, DesiredSize.Width - marginExtent.X), Math.Max(0, DesiredSize.Height - marginExtent.Y));

        // With rounding there is no unclipped desired size, so check against the clipped but unrounded desired size.
        return !rounder.IsEnabled ? unclipped : new(
            Math.Max(Math.Max(0, data.TransformedUnroundedDesiredSize.Width - marginExtent.X), unclipped.Width),
            Math.Max(Math.Max(0, data.TransformedUnroundedDesiredSize.Height - marginExtent.Y), unclipped.Height));
    }

    /// <summary>Completes the arrange of an element with a layout transform: aligns the transformed bounding box of the arranged content in the slot.</summary>
    /// <param name="finalSize">The local size the content is arranged at.</param>
    /// <param name="data">The layout transform snapshot.</param>
    private void ArrangeTransformedContent(Size finalSize, LayoutTransformData data)
    {
        var slot = ArrangingSlot;
        var margin = Margin;
        var rounder = GetLayoutRounder();
        var marginExtent = rounder.GetMarginExtent(margin);
        var inner = ArrangeOverride(finalSize);

        // The element does not know that layout clips it, so the render size is what ArrangeOverride returned.
        RenderSize = rounder.RoundSize(inner);
        var limited = rounder.RoundSize(new(Math.Min(inner.Width, _arrangeMaximumSize.Width), Math.Min(inner.Height, _arrangeMaximumSize.Height)));

        // Alignment works on the outer bounds of the transformed content.
        var outer = rounder.RoundSize(TransformSize(limited, data.Matrix));
        var client = rounder.RoundSize(GetLayoutClippingSize(slot.Size, marginExtent));
        _needsLayoutClip |= LayoutTransformMath.LessThan(limited.Width, inner.Width) || LayoutTransformMath.LessThan(limited.Height, inner.Height) ||
            LayoutTransformMath.LessThan(client.Width, outer.Width) || LayoutTransformMath.LessThan(client.Height, outer.Height);
        var offset = GetLayoutAlignmentOffset(client, outer);
        var render = RenderSize;
        Bounds = new(
            rounder.RoundX(offset.X + slot.X + margin.Left),
            rounder.RoundY(offset.Y + slot.Y + margin.Top),
            render.Width,
            render.Height);
    }

    /// <summary>Builds the clip of an element with a layout transform; the geometry carries the inverse transform into the local space.</summary>
    /// <param name="layoutSlotSize">The size of the slot assigned by the parent.</param>
    /// <param name="data">The layout transform snapshot.</param>
    /// <returns>The clip geometry, or null when nothing needs clipping.</returns>
#nullable disable annotations
    private Geometry CreateTransformedLayoutClip(Size layoutSlotSize, LayoutTransformData data)
#nullable restore annotations
    {
        var clipToBounds = ClipToBounds;
        if (!_needsLayoutClip && !clipToBounds)
        {
            return null;
        }

        var rounder = GetLayoutRounder();
        var clipLocally = GetLocalClipRect(rounder, clipToBounds, out var localRect);
        var inkTransformed = Rect.Transform(new(GetInkSizeLimitedByMaximum()), data.Matrix);
        var clippingSize = GetLayoutClippingSize(layoutSlotSize, Margin);
        var clipSlot = clipToBounds || LayoutTransformMath.LessThan(clippingSize.Width, inkTransformed.Width) ||
            LayoutTransformMath.LessThan(clippingSize.Height, inkTransformed.Height);
        if (!clipSlot)
        {
            return clipLocally ? CreateMirroredRectangle(localRect, GetMirrorMatrix()) : null;
        }

        var offset = GetLayoutAlignmentOffset(clippingSize, inkTransformed.Size);
        var slotRect = rounder.RoundRect(new(-offset.X + inkTransformed.X, -offset.Y + inkTransformed.Y, clippingSize.Width, clippingSize.Height));
        return CreateSlotClip(slotRect, data.Matrix, clipLocally ? localRect : null, GetMirrorMatrix());
    }

    /// <summary>Computes the local clip rectangle limited by the maximum size and whether it clips.</summary>
    /// <param name="rounder">The rounder of this element.</param>
    /// <param name="clipToBounds">Whether clipping to bounds is on.</param>
    /// <param name="localRect">The local clip rectangle.</param>
    /// <returns>Whether the rectangle clips the element.</returns>
    private bool GetLocalClipRect(LayoutRounder rounder, bool clipToBounds, out Rect localRect)
    {
        GetEffectiveDimensionBounds(out _, out var maximumWidth, out _, out var maximumHeight);
        var renderSize = RenderSize;
        var maxWidthClip = double.IsPositiveInfinity(maximumWidth) ? renderSize.Width : rounder.RoundX(maximumWidth);
        var maxHeightClip = double.IsPositiveInfinity(maximumHeight) ? renderSize.Height : rounder.RoundY(maximumHeight);
        localRect = rounder.RoundRect(new(0, 0, maxWidthClip, maxHeightClip));
        return clipToBounds || LayoutTransformMath.LessThan(maxWidthClip, renderSize.Width) || LayoutTransformMath.LessThan(maxHeightClip, renderSize.Height);
    }

    /// <summary>Stores the snapshot of a layout transform and the sizes the arrange pass needs from the measure pass.</summary>
    private sealed class LayoutTransformData
    {
        /// <summary>Gets or sets the unclipped, untransformed desired size.</summary>
        internal Size UntransformedDesiredSize { get; set; }

        /// <summary>Gets or sets the clipped, transformed and not rounded desired size.</summary>
        internal Size TransformedUnroundedDesiredSize { get; set; }

        /// <summary>Gets or sets the matrix of the layout transform at the last measure.</summary>
        internal Matrix Matrix { get; set; }
    }
}
