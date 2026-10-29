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
    Rect? RPF.Presentation.IVisualLayoutClipProvider.LayoutClip => _constraintLayoutClip;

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

    /// <summary>Checks whether layout needs bounded dimension handling.</summary>
    /// <returns>Whether a dimension differs from its default.</returns>
    private bool HasSizeConstraints()
    {
        if (_sizeConstraintsInitialized && _sizeConstraintChangeDepth == 0)
        {
            return _hasSizeConstraints;
        }

        var generation = _sizeConstraintGeneration;
        var hasSizeConstraints = MinWidth != 0 || MinHeight != 0 || !double.IsPositiveInfinity(MaxWidth) || !double.IsPositiveInfinity(MaxHeight) ||
            !double.IsNaN(Width) || !double.IsNaN(Height);
        if (_sizeConstraintChangeDepth == 0 && generation == _sizeConstraintGeneration)
        {
            _hasSizeConstraints = hasSizeConstraints;
            _sizeConstraintsInitialized = true;
        }

        return hasSizeConstraints;
    }

    /// <summary>Reads the cached effective bounds or resolves live dimensions during publication.</summary>
    /// <param name="minimumWidth">The effective minimum width.</param>
    /// <param name="maximumWidth">The effective maximum width.</param>
    /// <param name="minimumHeight">The effective minimum height.</param>
    /// <param name="maximumHeight">The effective maximum height.</param>
    private void GetEffectiveDimensionBounds(out double minimumWidth, out double maximumWidth, out double minimumHeight, out double maximumHeight)
    {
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

    /// <summary>Arranges retained content dimensions and clips overflow to the visible layout space.</summary>
    /// <param name="finalRect">The allocated layout rectangle.</param>
    /// <returns>The resolved element bounds.</returns>
    private Rect ResolveConstrainedArrangeRect(Rect finalRect)
    {
        var margin = Margin;
        var slotWidth = Math.Max(0, finalRect.Width - margin.Left - margin.Right);
        var slotHeight = Math.Max(0, finalRect.Height - margin.Top - margin.Bottom);
        GetEffectiveDimensionBounds(out var minimumWidth, out var maximumWidth, out var minimumHeight, out var maximumHeight);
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
