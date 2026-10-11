// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides framework element size constraints.</summary>
public partial class FrameworkElement : RPF.Presentation.IVisualLayoutClipProvider
{
    /// <summary>Identifies the minimum width property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty MinWidthProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(MinWidth),
            typeof(double),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsMinimumDimension);

    /// <summary>Identifies the minimum height property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty MinHeightProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(MinHeight),
            typeof(double),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsMinimumDimension);

    /// <summary>Identifies the maximum width property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty MaxWidthProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(MaxWidth),
            typeof(double),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(double.PositiveInfinity, FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsMaximumDimension);

    /// <summary>Identifies the maximum height property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty MaxHeightProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(MaxHeight),
            typeof(double),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(double.PositiveInfinity, FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsMaximumDimension);

    /// <summary>Retains content dimensions before clipping to the maximum and available space.</summary>
    private Size _unclippedDesiredSize;

    /// <summary>Stores the local rectangle shared by rendering and hit testing.</summary>
    private Rect? _constraintLayoutClip;

    /// <summary>Stores whether framework layout required clipping in the current arrangement.</summary>
    private bool _needsLayoutClip;

    /// <summary>Stores the effective maxima captured before invoking the arrangement callback.</summary>
    private Size _arrangeMaximumSize;

    /// <summary>Stores whether the effective size constraints have been inspected.</summary>
    private bool _sizeConstraintsInitialized;

    /// <summary>Stores whether the effective dimensions require bounded layout.</summary>
    private bool _hasSizeConstraints;

    /// <summary>Counts constraint changes whose effective values are being published.</summary>
    private int _sizeConstraintChangeDepth;

    /// <summary>Tracks changes while effective dimension bounds are being read.</summary>
    private int _sizeConstraintGeneration;

    /// <summary>Stores whether the effective dimension bounds have been inspected.</summary>
    private bool _dimensionBoundsInitialized;

    /// <summary>Stores the effective minimum width.</summary>
    private double _effectiveMinimumWidth;

    /// <summary>Stores the effective maximum width.</summary>
    private double _effectiveMaximumWidth;

    /// <summary>Stores the effective minimum height.</summary>
    private double _effectiveMinimumHeight;

    /// <summary>Stores the effective maximum height.</summary>
    private double _effectiveMaximumHeight;

    /// <summary>Gets or sets the minimum width.</summary>
    public double MinWidth { get => (double)GetValue(MinWidthProperty)!; set => SetValue(MinWidthProperty, value); }

    /// <summary>Gets or sets the minimum height.</summary>
    public double MinHeight { get => (double)GetValue(MinHeightProperty)!; set => SetValue(MinHeightProperty, value); }

    /// <summary>Gets or sets the maximum width.</summary>
    public double MaxWidth { get => (double)GetValue(MaxWidthProperty)!; set => SetValue(MaxWidthProperty, value); }

    /// <summary>Gets or sets the maximum height.</summary>
    public double MaxHeight { get => (double)GetValue(MaxHeightProperty)!; set => SetValue(MaxHeightProperty, value); }

    /// <summary>Gets the clip computed by the latest arrangement.</summary>
    Rect? RPF.Presentation.IVisualLayoutClipProvider.LayoutClip =>
        IsReadingSupplementalLayoutClip || _layoutTransformData is not null || _isMirrored ? null : _constraintLayoutClip;

    /// <summary>Reads the bounds that fix the layout size of an element that is laid out at the size of a native window.</summary>
    /// <param name="minimumWidth">Receives the minimum width.</param>
    /// <param name="maximumWidth">Receives the maximum width.</param>
    /// <param name="minimumHeight">Receives the minimum height.</param>
    /// <param name="maximumHeight">Receives the maximum height.</param>
    /// <returns>Whether the element has such bounds.</returns>
    internal virtual bool TryGetClientLayoutBounds(out double minimumWidth, out double maximumWidth, out double minimumHeight, out double maximumHeight)
    {
        minimumWidth = 0;
        maximumWidth = 0;
        minimumHeight = 0;
        maximumHeight = 0;
        return false;
    }

    /// <inheritdoc />
#nullable disable annotations
    protected override Geometry GetLayoutClip(Size layoutSlotSize)
#nullable restore annotations
    {
        if (_layoutTransformData is { } layoutTransform)
        {
            return CreateTransformedLayoutClip(layoutSlotSize, layoutTransform);
        }

        var clipToBounds = ClipToBounds;
        var clip = _needsLayoutClip || clipToBounds ? CreateFrameworkLayoutClip(layoutSlotSize, clipToBounds) : null;
        if (clip is not null && GetMirrorMatrix() is { } mirror)
        {
            clip.Transform = FreezeMatrix(mirror);
        }

        return clip;
    }

    /// <summary>Computes the available content size inside the layout margins.</summary>
    /// <param name="slotSize">The parent-assigned size.</param>
    /// <param name="margin">The element's margin.</param>
    /// <returns>The nonnegative content slot size.</returns>
    private static Size GetLayoutClippingSize(Size slotSize, Thickness margin) =>
        GetLayoutClippingSize(slotSize, new Vector(margin.Left + margin.Right, margin.Top + margin.Bottom));

    /// <summary>Computes the available content size inside the layout margins.</summary>
    /// <param name="slotSize">The parent-assigned size.</param>
    /// <param name="marginExtent">The horizontal extent in x and the vertical extent in y of the element's margin.</param>
    /// <returns>The nonnegative content slot size.</returns>
    private static Size GetLayoutClippingSize(Size slotSize, Vector marginExtent) => new(
        Math.Max(0, slotSize.Width - marginExtent.X),
        Math.Max(0, slotSize.Height - marginExtent.Y));

    /// <summary>Builds the local clip from effective maximum dimensions or the ink size for unbounded axes.</summary>
    /// <param name="ink">The render size.</param>
    /// <param name="maximumWidth">The effective maximum width.</param>
    /// <param name="maximumHeight">The effective maximum height.</param>
    /// <returns>The local clip before accounting for the parent slot.</returns>
    private static Rect GetLocalLayoutClipRect(Size ink, double maximumWidth, double maximumHeight) => new(
        0,
        0,
        double.IsPositiveInfinity(maximumWidth) ? ink.Width : maximumWidth,
        double.IsPositiveInfinity(maximumHeight) ? ink.Height : maximumHeight);

    /// <summary>Checks whether either dimension of a size is smaller.</summary>
    /// <param name="value">The first size.</param>
    /// <param name="other">The second size.</param>
    /// <returns>Whether the first size is smaller on either axis.</returns>
    private static bool IsLayoutSizeSmaller(Size value, Size other) =>
        IsLayoutDimensionSmaller(value.Width, other.Width) || IsLayoutDimensionSmaller(value.Height, other.Height);

    /// <summary>Compares layout dimensions with the layout coordinate tolerance.</summary>
    /// <param name="value">The first dimension.</param>
    /// <param name="other">The second dimension.</param>
    /// <returns>Whether the first dimension is smaller by more than the tolerance.</returns>
    private static bool IsLayoutDimensionSmaller(double value, double other) => value < other && !AreLayoutCoordinatesClose(value, other);

    /// <summary>Sizes an arranged axis using the desired size, dimension bounds, and alignment.</summary>
    /// <param name="desired">The unclipped desired dimension.</param>
    /// <param name="slot">The available content dimension.</param>
    /// <param name="minimum">The effective minimum.</param>
    /// <param name="maximum">The effective maximum.</param>
    /// <param name="stretch">Whether the axis is stretched.</param>
    /// <returns>The dimension to arrange.</returns>
    private static double GetConstrainedArrangeDimension(double desired, double slot, double minimum, double maximum, bool stretch) =>
        Math.Max(desired, stretch ? Math.Min(slot, maximum) : minimum);

    /// <summary>Validates a finite, nonnegative minimum dimension.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is valid.</returns>
    private static bool IsMinimumDimension(object? value) => value is double dimension && dimension >= 0 && double.IsFinite(dimension);

    /// <summary>Validates a nonnegative maximum dimension, including positive infinity.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is valid.</returns>
    private static bool IsMaximumDimension(object? value) => value is double dimension && dimension >= 0;

    /// <summary>Validates an automatic or finite, nonnegative explicit dimension.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is valid.</returns>
    private static bool IsExplicitDimension(object? value) => value is double dimension &&
        (double.IsNaN(dimension) || (dimension >= 0 && double.IsFinite(dimension)));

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

    /// <summary>Checks whether a property changes the effective size constraints.</summary>
    /// <param name="property">The property being changed.</param>
    /// <returns>Whether the property defines an explicit, minimum, or maximum dimension.</returns>
    private static bool IsSizeConstraintProperty(DependencyProperty property) =>
        ReferenceEquals(property, MinWidthProperty) || ReferenceEquals(property, MinHeightProperty) ||
        ReferenceEquals(property, MaxWidthProperty) || ReferenceEquals(property, MaxHeightProperty) ||
        ReferenceEquals(property, WidthProperty) || ReferenceEquals(property, HeightProperty);

    /// <summary>Calculates the geometry that clips the rendered ink to the local maxima and parent slot.</summary>
    /// <param name="layoutSlotSize">The parent-assigned slot size.</param>
    /// <param name="clipToBounds">Whether clipping to bounds was explicitly enabled.</param>
    /// <returns>The combined layout rectangle, if layout clips the ink.</returns>
    private RectangleGeometry? CreateFrameworkLayoutClip(Size layoutSlotSize, bool clipToBounds)
    {
        var slot = GetLayoutClippingSize(layoutSlotSize, Margin);
        var renderSize = RenderSize;
        if (renderSize.IsEmpty)
        {
            return clipToBounds ? new RectangleGeometry(Rect.Empty) : null;
        }

        var rounder = GetLayoutRounder();
        var maximumWidth = double.PositiveInfinity;
        var maximumHeight = double.PositiveInfinity;
        if (HasSizeConstraints())
        {
            GetEffectiveDimensionBounds(out _, out maximumWidth, out _, out maximumHeight);
            maximumWidth = rounder.RoundX(maximumWidth);
            maximumHeight = rounder.RoundY(maximumHeight);
        }

        var inkSize = new Size(Math.Min(renderSize.Width, maximumWidth), Math.Min(renderSize.Height, maximumHeight));
        var clipLocally = clipToBounds || IsLayoutSizeSmaller(inkSize, renderSize);
        var clipToSlot = clipToBounds || IsLayoutSizeSmaller(slot, inkSize);
        if (!clipLocally && !clipToSlot)
        {
            return null;
        }

        var localClip = rounder.RoundRect(GetLocalLayoutClipRect(renderSize, maximumWidth, maximumHeight));
        if (!clipToSlot)
        {
            return new(localClip);
        }

        var offset = GetLayoutAlignmentOffset(slot, inkSize);
        var slotClip = rounder.RoundRect(new(-offset.X, -offset.Y, slot.Width, slot.Height));
        if (clipLocally)
        {
            slotClip.Intersect(localClip);
        }

        return new(slotClip);
    }

    /// <summary>Positions clipped ink in its content slot using the layout alignments.</summary>
    /// <param name="slot">The content slot size.</param>
    /// <param name="ink">The visible ink size.</param>
    /// <returns>The alignment displacement in the parent coordinate space.</returns>
    private Vector GetLayoutAlignmentOffset(Size slot, Size ink)
    {
        const double CenterAlignmentDivisor = 2;
        var horizontal = slot.Width - ink.Width;
        var vertical = slot.Height - ink.Height;
        return new(
            HorizontalAlignment switch
            {
                HorizontalAlignment.Center => horizontal / CenterAlignmentDivisor,
                HorizontalAlignment.Right => horizontal,
                HorizontalAlignment.Stretch => Math.Max(0, horizontal / CenterAlignmentDivisor),
                _ => 0,
            },
            VerticalAlignment switch
            {
                VerticalAlignment.Center => vertical / CenterAlignmentDivisor,
                VerticalAlignment.Bottom => vertical,
                VerticalAlignment.Stretch => Math.Max(0, vertical / CenterAlignmentDivisor),
                _ => 0,
            });
    }

    /// <summary>Checks whether layout needs bounded dimension handling.</summary>
    /// <returns>Whether a dimension differs from its default.</returns>
    private bool HasSizeConstraints()
    {
        if (this is Window { ClientLayoutSize: not null })
        {
            return true;
        }

        if (_sizeConstraintsInitialized && _sizeConstraintChangeDepth == 0)
        {
            return _hasSizeConstraints;
        }

        var generation = _sizeConstraintGeneration;
        var hasSizeConstraints = ReadSizeConstraints();
        if (_sizeConstraintChangeDepth == 0 && generation == _sizeConstraintGeneration)
        {
            _hasSizeConstraints = hasSizeConstraints;
            _sizeConstraintsInitialized = true;
        }

        return hasSizeConstraints;
    }

    /// <summary>Reads whether any size property changes the default layout bounds.</summary>
    /// <returns>Whether explicit constraints are present.</returns>
    private bool ReadSizeConstraints() => MinWidth != 0 || MinHeight != 0 ||
        !double.IsPositiveInfinity(MaxWidth) || !double.IsPositiveInfinity(MaxHeight) ||
        !double.IsNaN(Width) || !double.IsNaN(Height);

    /// <summary>Reads the cached effective bounds or resolves live dimensions during publication.</summary>
    /// <param name="minimumWidth">The effective minimum width.</param>
    /// <param name="maximumWidth">The effective maximum width.</param>
    /// <param name="minimumHeight">The effective minimum height.</param>
    /// <param name="maximumHeight">The effective maximum height.</param>
    private void GetEffectiveDimensionBounds(out double minimumWidth, out double maximumWidth, out double minimumHeight, out double maximumHeight)
    {
        if (TryGetClientLayoutBounds(out minimumWidth, out maximumWidth, out minimumHeight, out maximumHeight))
        {
            return;
        }

        if (_dimensionBoundsInitialized && _sizeConstraintChangeDepth == 0)
        {
            minimumWidth = _effectiveMinimumWidth;
            maximumWidth = _effectiveMaximumWidth;
            minimumHeight = _effectiveMinimumHeight;
            maximumHeight = _effectiveMaximumHeight;
            return;
        }

        var generation = _sizeConstraintGeneration;
        GetDimensionBounds(Width, MinWidth, MaxWidth, out minimumWidth, out maximumWidth);
        GetDimensionBounds(Height, MinHeight, MaxHeight, out minimumHeight, out maximumHeight);
        if (_sizeConstraintChangeDepth != 0 || generation != _sizeConstraintGeneration)
        {
            return;
        }

        _effectiveMinimumWidth = minimumWidth;
        _effectiveMaximumWidth = maximumWidth;
        _effectiveMinimumHeight = minimumHeight;
        _effectiveMaximumHeight = maximumHeight;
        _dimensionBoundsInitialized = true;
    }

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
        GetEffectiveDimensionBounds(out var minimumWidth, out var maximumWidth, out var minimumHeight, out var maximumHeight);
        var desired = MeasureCore(new(
            Math.Max(minimumWidth, Math.Min(availableWidth, maximumWidth)),
            Math.Max(minimumHeight, Math.Min(availableHeight, maximumHeight))));
        _unclippedDesiredSize = new(Math.Max(minimumWidth, desired.Width), Math.Max(minimumHeight, desired.Height));
        return new(
            Math.Max(0, Math.Min(availableSize.Width, Math.Min(maximumWidth, _unclippedDesiredSize.Width) + horizontalMargin)),
            Math.Max(0, Math.Min(availableSize.Height, Math.Min(maximumHeight, _unclippedDesiredSize.Height) + verticalMargin)));
    }

    /// <summary>Records whether the arrangement's actual ink exceeded the slot or effective maxima.</summary>
    /// <param name="slot">The available space inside the layout margins.</param>
    private void RecordRenderSizeClipping(Size slot)
    {
        var ink = RenderSize;
        if (_needsLayoutClip || ink.IsEmpty)
        {
            return;
        }

        var clippedInk = new Size(Math.Min(ink.Width, _arrangeMaximumSize.Width), Math.Min(ink.Height, _arrangeMaximumSize.Height));
        _needsLayoutClip = IsLayoutSizeSmaller(clippedInk, ink) || IsLayoutSizeSmaller(slot, clippedInk);
    }

    /// <summary>Arranges retained content dimensions and clips overflow to the visible layout space.</summary>
    /// <param name="finalRect">The allocated layout rectangle.</param>
    /// <param name="slot">The available space inside the layout margins.</param>
    /// <param name="margin">The element's margin.</param>
    /// <returns>The resolved element bounds.</returns>
    private Rect ResolveConstrainedArrangeRect(Rect finalRect, Size slot, Thickness margin)
    {
        var rounder = GetLayoutRounder();
        GetEffectiveDimensionBounds(out var minimumWidth, out var maximumWidth, out var minimumHeight, out var maximumHeight);
        minimumWidth = rounder.RoundX(minimumWidth);
        maximumWidth = rounder.RoundX(maximumWidth);
        minimumHeight = rounder.RoundY(minimumHeight);
        maximumHeight = rounder.RoundY(maximumHeight);
        _arrangeMaximumSize = new(maximumWidth, maximumHeight);
        var unclipped = GetArrangeUnclippedSize(rounder, margin);
        var stretchWidth = HorizontalAlignment == HorizontalAlignment.Stretch;
        var stretchHeight = VerticalAlignment == VerticalAlignment.Stretch;
        var width = GetConstrainedArrangeDimension(unclipped.Width, slot.Width, minimumWidth, maximumWidth, stretchWidth);
        var height = GetConstrainedArrangeDimension(unclipped.Height, slot.Height, minimumHeight, maximumHeight, stretchHeight);
        _needsLayoutClip = IsLayoutSizeSmaller(slot, unclipped) ||
            (stretchWidth && IsLayoutDimensionSmaller(width, slot.Width)) ||
            (stretchHeight && IsLayoutDimensionSmaller(height, slot.Height));
        var arrangeSize = rounder.RoundSize(new(width, height));
        width = arrangeSize.Width;
        height = arrangeSize.Height;
        var ink = rounder.RoundSize(new(Math.Min(width, maximumWidth), Math.Min(height, maximumHeight)));
        var offset = GetLayoutAlignmentOffset(rounder.RoundSize(slot), ink);
        var clipX = Math.Max(0, -offset.X);
        var clipY = Math.Max(0, -offset.Y);
        var clipWidth = Math.Max(0, Math.Min(ink.Width, slot.Width - offset.X) - clipX);
        var clipHeight = Math.Max(0, Math.Min(ink.Height, slot.Height - offset.Y) - clipY);
        _constraintLayoutClip = clipX <= 0 && clipY <= 0 && clipWidth >= width && clipHeight >= height
            ? null
            : rounder.RoundRect(new(clipX, clipY, clipWidth, clipHeight));
        return new(rounder.RoundX(finalRect.X + margin.Left + offset.X), rounder.RoundY(finalRect.Y + margin.Top + offset.Y), width, height);
    }
}
