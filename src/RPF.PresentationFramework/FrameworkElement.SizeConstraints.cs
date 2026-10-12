// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides framework element size constraints.</summary>
public partial class FrameworkElement : RPF.Presentation.IVisualLayoutClipProvider
{
    /// <summary>Identifies the minimum width property.</summary>
    public static readonly DependencyProperty MinWidthProperty = DependencyProperty.Register(
        nameof(MinWidth),
        typeof(double),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsMinimumDimension);

    /// <summary>Identifies the minimum height property.</summary>
    public static readonly DependencyProperty MinHeightProperty = DependencyProperty.Register(
        nameof(MinHeight),
        typeof(double),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsMinimumDimension);

    /// <summary>Identifies the maximum width property.</summary>
    public static readonly DependencyProperty MaxWidthProperty = DependencyProperty.Register(
        nameof(MaxWidth),
        typeof(double),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(double.PositiveInfinity, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsMaximumDimension);

    /// <summary>Identifies the maximum height property.</summary>
    public static readonly DependencyProperty MaxHeightProperty = DependencyProperty.Register(
        nameof(MaxHeight),
        typeof(double),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(double.PositiveInfinity, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsMaximumDimension);

    /// <summary>Retains content dimensions before clipping to the maximum and available space.</summary>
    private Size _unclippedDesiredSize;

    /// <summary>Stores the local rectangle shared by rendering and hit testing.</summary>
    private Rect? _constraintLayoutClip;

    /// <summary>Gets or sets the minimum width.</summary>
    public double MinWidth { get => (double)GetValue(MinWidthProperty)!; set => SetValue(MinWidthProperty, value); }

    /// <summary>Gets or sets the minimum height.</summary>
    public double MinHeight { get => (double)GetValue(MinHeightProperty)!; set => SetValue(MinHeightProperty, value); }

    /// <summary>Gets or sets the maximum width.</summary>
    public double MaxWidth { get => (double)GetValue(MaxWidthProperty)!; set => SetValue(MaxWidthProperty, value); }

    /// <summary>Gets or sets the maximum height.</summary>
    public double MaxHeight { get => (double)GetValue(MaxHeightProperty)!; set => SetValue(MaxHeightProperty, value); }

    /// <summary>Gets the clip computed by the latest arrangement.</summary>
    Rect? RPF.Presentation.IVisualLayoutClipProvider.LayoutClip => _constraintLayoutClip;

    /// <summary>Validates a finite, nonnegative minimum dimension.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is valid.</returns>
    private static bool IsMinimumDimension(object? value) => value is double dimension && dimension >= 0 && double.IsFinite(dimension);

    /// <summary>Validates a nonnegative maximum dimension, including positive infinity.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is valid.</returns>
    private static bool IsMaximumDimension(object? value) => value is double dimension && dimension >= 0;

    /// <summary>Combines explicit dimensions with minimum and maximum bounds.</summary>
    /// <param name="explicitDimension">The explicit dimension or NaN.</param>
    /// <param name="minimum">The minimum dimension.</param>
    /// <param name="maximum">The maximum dimension.</param>
    /// <param name="effectiveMinimum">The effective lower bound.</param>
    /// <param name="effectiveMaximum">The effective upper bound.</param>
    private static void GetDimensionBounds(double explicitDimension, double minimum, double maximum, out double effectiveMinimum, out double effectiveMaximum)
    {
        effectiveMaximum = Math.Max(minimum, maximum);
        effectiveMinimum = minimum;
        if (double.IsNaN(explicitDimension))
        {
            return;
        }

        effectiveMinimum = Math.Max(minimum, Math.Min(explicitDimension, effectiveMaximum));
        effectiveMaximum = effectiveMinimum;
    }

    /// <summary>Checks whether layout needs bounded dimension handling.</summary>
    /// <returns>Whether a minimum or maximum differs from its default.</returns>
    private bool HasSizeConstraints() => MinWidth != 0 || MinHeight != 0 || !double.IsPositiveInfinity(MaxWidth) || !double.IsPositiveInfinity(MaxHeight);

    /// <summary>Measures bounded content and retains its unclipped dimensions for arrangement.</summary>
    /// <param name="availableSize">The allocated layout space.</param>
    /// <returns>The desired size visible to the parent.</returns>
    private Size MeasureConstrainedLayout(Size availableSize)
    {
        var margin = Margin;
        var horizontalMargin = margin.Left + margin.Right;
        var verticalMargin = margin.Top + margin.Bottom;
        var availableWidth = Math.Max(0, availableSize.Width - horizontalMargin);
        var availableHeight = Math.Max(0, availableSize.Height - verticalMargin);
        GetDimensionBounds(Width, MinWidth, MaxWidth, out var minimumWidth, out var maximumWidth);
        GetDimensionBounds(Height, MinHeight, MaxHeight, out var minimumHeight, out var maximumHeight);
        var desired = MeasureCore(new(
            Math.Max(minimumWidth, Math.Min(availableWidth, maximumWidth)),
            Math.Max(minimumHeight, Math.Min(availableHeight, maximumHeight))));
        _unclippedDesiredSize = new(Math.Max(minimumWidth, desired.Width), Math.Max(minimumHeight, desired.Height));
        return new(
            Math.Max(0, Math.Min(availableSize.Width, Math.Min(maximumWidth, _unclippedDesiredSize.Width) + horizontalMargin)),
            Math.Max(0, Math.Min(availableSize.Height, Math.Min(maximumHeight, _unclippedDesiredSize.Height) + verticalMargin)));
    }

    /// <summary>Arranges retained content dimensions and clips overflow to the visible layout space.</summary>
    /// <param name="finalRect">The allocated layout rectangle.</param>
    /// <returns>The resolved element bounds.</returns>
    private Rect ResolveConstrainedArrangeRect(in Rect finalRect)
    {
        var margin = Margin;
        var slotWidth = Math.Max(0, finalRect.Width - margin.Left - margin.Right);
        var slotHeight = Math.Max(0, finalRect.Height - margin.Top - margin.Bottom);
        GetDimensionBounds(Width, MinWidth, MaxWidth, out var minimumWidth, out var maximumWidth);
        GetDimensionBounds(Height, MinHeight, MaxHeight, out var minimumHeight, out var maximumHeight);
        var horizontalAlignment = HorizontalAlignment;
        var verticalAlignment = VerticalAlignment;
        var width = Math.Max(_unclippedDesiredSize.Width, horizontalAlignment == HorizontalAlignment.Stretch ? Math.Min(slotWidth, maximumWidth) : minimumWidth);
        var height = Math.Max(_unclippedDesiredSize.Height, verticalAlignment == VerticalAlignment.Stretch ? Math.Min(slotHeight, maximumHeight) : minimumHeight);
        var inkWidth = Math.Min(width, maximumWidth);
        var inkHeight = Math.Min(height, maximumHeight);
        const double CenterAlignmentDivisor = 2;
        var horizontalOffset = horizontalAlignment switch
        {
            HorizontalAlignment.Center => (slotWidth - inkWidth) / CenterAlignmentDivisor,
            HorizontalAlignment.Right => slotWidth - inkWidth,
            HorizontalAlignment.Stretch => Math.Max(0, (slotWidth - inkWidth) / CenterAlignmentDivisor),
            _ => 0,
        };
        var verticalOffset = verticalAlignment switch
        {
            VerticalAlignment.Center => (slotHeight - inkHeight) / CenterAlignmentDivisor,
            VerticalAlignment.Bottom => slotHeight - inkHeight,
            VerticalAlignment.Stretch => Math.Max(0, (slotHeight - inkHeight) / CenterAlignmentDivisor),
            _ => 0,
        };
        var clipX = Math.Max(0, -horizontalOffset);
        var clipY = Math.Max(0, -verticalOffset);
        var clipWidth = Math.Max(0, Math.Min(inkWidth, slotWidth - horizontalOffset) - clipX);
        var clipHeight = Math.Max(0, Math.Min(inkHeight, slotHeight - verticalOffset) - clipY);
        _constraintLayoutClip = clipX <= 0 && clipY <= 0 && clipWidth >= width && clipHeight >= height
            ? null
            : new(clipX, clipY, clipWidth, clipHeight);
        return new(finalRect.X + margin.Left + horizontalOffset, finalRect.Y + margin.Top + verticalOffset, width, height);
    }
}
