// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

/// <summary>Lays out a decrease repeat button, a thumb and an increase repeat button along a range.</summary>
public class Track : FrameworkElement
{
    /// <summary>Identifies the IsDirectionReversed dependency property.</summary>
    public static readonly DependencyProperty IsDirectionReversedProperty = DependencyProperty.Register(
        nameof(IsDirectionReversed),
        typeof(bool),
        typeof(Track),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the Maximum dependency property.</summary>
    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum),
        typeof(double),
        typeof(Track),
        new FrameworkPropertyMetadata(DefaultMaximum, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the Minimum dependency property.</summary>
    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum),
        typeof(double),
        typeof(Track),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the Orientation dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(Track),
        new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the Value dependency property.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(Track),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the ViewportSize dependency property.</summary>
    public static readonly DependencyProperty ViewportSizeProperty = DependencyProperty.Register(
        nameof(ViewportSize),
        typeof(double),
        typeof(Track),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>The number of parts a track can hold.</summary>
    private const int PartCount = 3;

    /// <summary>The default upper bound of the range.</summary>
    private const double DefaultMaximum = 100D;

    /// <summary>The decrease repeat button placed before the thumb.</summary>
    private RepeatButton? _decreaseRepeatButton;

    /// <summary>The thumb that represents the current value.</summary>
    private Thumb? _thumb;

    /// <summary>The increase repeat button placed after the thumb.</summary>
    private RepeatButton? _increaseRepeatButton;

    /// <summary>Gets or sets a value that indicates whether the range runs from right to left or bottom to top.</summary>
    public bool IsDirectionReversed { get => (bool)GetValue(IsDirectionReversedProperty)!; set => SetValue(IsDirectionReversedProperty, value); }

    /// <summary>Gets or sets the upper bound of the range.</summary>
    public double Maximum { get => (double)GetValue(MaximumProperty)!; set => SetValue(MaximumProperty, value); }

    /// <summary>Gets or sets the lower bound of the range.</summary>
    public double Minimum { get => (double)GetValue(MinimumProperty)!; set => SetValue(MinimumProperty, value); }

    /// <summary>Gets or sets the direction along which the track lays out its parts.</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty)!; set => SetValue(OrientationProperty, value); }

    /// <summary>Gets or sets the current value, which positions the thumb within the range.</summary>
    public double Value { get => (double)GetValue(ValueProperty)!; set => SetValue(ValueProperty, value); }

    /// <summary>Gets or sets the size of the visible portion, which sets the thumb length.</summary>
    public double ViewportSize { get => (double)GetValue(ViewportSizeProperty)!; set => SetValue(ViewportSizeProperty, value); }

    /// <summary>Gets or sets the decrease repeat button placed before the thumb.</summary>
    public RepeatButton? DecreaseRepeatButton
    {
        get => _decreaseRepeatButton;
        set
        {
            ReplacePart(ref _decreaseRepeatButton, value);
        }
    }

    /// <summary>Gets or sets the increase repeat button placed after the thumb.</summary>
    public RepeatButton? IncreaseRepeatButton
    {
        get => _increaseRepeatButton;
        set
        {
            ReplacePart(ref _increaseRepeatButton, value);
        }
    }

    /// <summary>Gets or sets the thumb that represents the current value.</summary>
    public Thumb? Thumb
    {
        get => _thumb;
        set
        {
            ReplacePart(ref _thumb, value);
        }
    }

    /// <summary>Gets the number of parts currently set.</summary>
    protected override int VisualChildrenCount => Parts().Count;

    /// <summary>Converts a distance along the track into a value within the range.</summary>
    /// <param name="horizontal">The horizontal distance from the start of the track.</param>
    /// <param name="vertical">The vertical distance from the start of the track.</param>
    /// <returns>The value at the distance.</returns>
    public virtual double ValueFromDistance(double horizontal, double vertical)
    {
        var distance = IsHorizontal() ? horizontal : vertical;
        var length = IsHorizontal() ? RenderSize.Width : RenderSize.Height;
        var span = Math.Max(0, length - ThumbLength(length));
        if (span <= 0)
        {
            return Minimum;
        }

        var fraction = Math.Clamp(distance / span, 0, 1);
        if (IsDirectionReversed)
        {
            fraction = 1 - fraction;
        }

        return Minimum + (fraction * (Maximum - Minimum));
    }

    /// <summary>Converts a point within the track into a value within the range.</summary>
    /// <param name="point">The point relative to the track.</param>
    /// <returns>The value at the point.</returns>
    public virtual double ValueFromPoint(Point point) => ValueFromDistance(point.X, point.Y);

    /// <summary>Gets the part at the requested index in layout order.</summary>
    /// <param name="index">The visual child index.</param>
    /// <returns>The requested part.</returns>
    protected override Visual GetVisualChild(int index)
    {
        var parts = Parts();
        if ((uint)index >= (uint)parts.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return parts[index];
    }

    /// <summary>Measures every part and returns the main-axis sum and the largest cross-axis size, limited to the constraint.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size of the track.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Track override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Track override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        double main = 0;
        double cross = 0;
        foreach (var part in Parts())
        {
            part.Measure(constraint);
            main += IsHorizontal() ? part.DesiredSize.Width : part.DesiredSize.Height;
            cross = Math.Max(cross, IsHorizontal() ? part.DesiredSize.Height : part.DesiredSize.Width);
        }

        return IsHorizontal()
            ? new(Math.Min(main, constraint.Width), Math.Min(cross, constraint.Height))
            : new(Math.Min(cross, constraint.Width), Math.Min(main, constraint.Height));
    }

    /// <summary>Places the decrease button, the thumb and the increase button along the range.</summary>
    /// <param name="arrangeSize">The allocated size.</param>
    /// <returns>The arranged size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Track override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Track override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var length = IsHorizontal() ? arrangeSize.Width : arrangeSize.Height;
        var thumbLength = ThumbLength(length);
        var offset = ThumbOffset(length, thumbLength);

        ArrangePart(_decreaseRepeatButton, 0, offset, arrangeSize);
        ArrangePart(_thumb, offset, thumbLength, arrangeSize);
        ArrangePart(_increaseRepeatButton, offset + thumbLength, Math.Max(0, length - offset - thumbLength), arrangeSize);
        return arrangeSize;
    }

    /// <summary>Gets a value that indicates whether the track is horizontal.</summary>
    /// <returns>True when the orientation is horizontal.</returns>
    private bool IsHorizontal() => Orientation == Orientation.Horizontal;

    /// <summary>Lists the parts that are currently set in layout order.</summary>
    /// <returns>The parts in decrease, thumb, increase order.</returns>
    private List<UIElement> Parts()
    {
        var parts = new List<UIElement>(PartCount);
        if (_decreaseRepeatButton is not null)
        {
            parts.Add(_decreaseRepeatButton);
        }

        if (_thumb is not null)
        {
            parts.Add(_thumb);
        }

        if (_increaseRepeatButton is not null)
        {
            parts.Add(_increaseRepeatButton);
        }

        return parts;
    }

    /// <summary>Replaces one part and keeps the visual tree in step with it.</summary>
    /// <typeparam name="T">The part type.</typeparam>
    /// <param name="field">The stored part.</param>
    /// <param name="value">The new part, or null to remove it.</param>
    private void ReplacePart<T>(ref T? field, T? value)
        where T : UIElement
    {
        if (ReferenceEquals(field, value))
        {
            return;
        }

        if (field is not null)
        {
            RemoveVisualChild(field);
        }

        field = value;
        if (field is not null)
        {
            AddVisualChild(field);
        }

        InvalidateMeasure();
    }

    /// <summary>Computes the thumb length from the viewport share of the total range, never below the thumb's own size.</summary>
    /// <param name="length">The track length along the main axis.</param>
    /// <returns>The thumb length.</returns>
    private double ThumbLength(double length)
    {
        var thumbDesired = MainAxisSize(_thumb);
        var range = Maximum - Minimum;
        if (ViewportSize <= 0 || range <= 0)
        {
            return thumbDesired;
        }

        var share = length * ViewportSize / (range + ViewportSize);
        return Math.Min(length, Math.Max(thumbDesired, share));
    }

    /// <summary>Gets the desired size of a part along the main axis, or zero when the part is absent.</summary>
    /// <param name="part">The part, or null.</param>
    /// <returns>The desired main-axis size.</returns>
    private double MainAxisSize(UIElement? part)
    {
        if (part is null)
        {
            return 0;
        }

        return IsHorizontal() ? part.DesiredSize.Width : part.DesiredSize.Height;
    }

    /// <summary>Computes how far the thumb sits from the start of the track.</summary>
    /// <param name="length">The track length along the main axis.</param>
    /// <param name="thumbLength">The thumb length along the main axis.</param>
    /// <returns>The offset of the thumb from the start of the track.</returns>
    private double ThumbOffset(double length, double thumbLength)
    {
        var range = Maximum - Minimum;
        var fraction = range > 0 ? Math.Clamp((Value - Minimum) / range, 0, 1) : 0;
        if (IsDirectionReversed)
        {
            fraction = 1 - fraction;
        }

        return fraction * Math.Max(0, length - thumbLength);
    }

    /// <summary>Arranges one part over the given span along the main axis, spanning the full cross axis.</summary>
    /// <param name="part">The part to arrange, or null when the part is absent.</param>
    /// <param name="start">The start of the span along the main axis.</param>
    /// <param name="span">The length of the span along the main axis.</param>
    /// <param name="arrangeSize">The allocated size of the track.</param>
    private void ArrangePart(UIElement? part, double start, double span, Size arrangeSize)
    {
        if (part is null)
        {
            return;
        }

        part.Arrange(IsHorizontal()
            ? new Rect(start, 0, span, arrangeSize.Height)
            : new Rect(0, start, arrangeSize.Width, span));
    }
}
