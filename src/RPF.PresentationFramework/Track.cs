// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Track.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Data;

namespace System.Windows.Controls.Primitives;

/// <summary>Lays out a decrease repeat button, a thumb and an increase repeat button along a range, as the track of a scroll bar or a slider.</summary>
public class Track : FrameworkElement
{
    /// <summary>Identifies the Orientation dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(Track),
        new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure),
        ScrollBar.IsValidOrientation);

    /// <summary>Identifies the Minimum dependency property.</summary>
    public static readonly DependencyProperty MinimumProperty = RangeBase.MinimumProperty.AddOwner(
        typeof(Track),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the Maximum dependency property.</summary>
    public static readonly DependencyProperty MaximumProperty = RangeBase.MaximumProperty.AddOwner(
        typeof(Track),
        new FrameworkPropertyMetadata(1D, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the Value dependency property.</summary>
    public static readonly DependencyProperty ValueProperty = RangeBase.ValueProperty.AddOwner(
        typeof(Track),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the ViewportSize dependency property.</summary>
    public static readonly DependencyProperty ViewportSizeProperty = DependencyProperty.Register(
        nameof(ViewportSize),
        typeof(double),
        typeof(Track),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsArrange),
        IsValidViewport);

    /// <summary>Identifies the IsDirectionReversed dependency property.</summary>
    public static readonly DependencyProperty IsDirectionReversedProperty = DependencyProperty.Register(
        nameof(IsDirectionReversed),
        typeof(bool),
        typeof(Track),
        new FrameworkPropertyMetadata(false));

    /// <summary>The number of parts a track can hold.</summary>
    private const int PartCount = 3;

    /// <summary>The highest index a replaced part can have before the parts after it move down.</summary>
    private const int LastPartIndex = 2;

    /// <summary>Half of a length, which places a point at the center of a part.</summary>
    private const double Half = 0.5;

    /// <summary>The message of the exception thrown when the same button is set as both repeat buttons.</summary>
    private const string SameButtonsMessage = "Must set IncreaseRepeatButton and DecreaseRepeatButton properties of Track to different RepeatButton instances.";

    /// <summary>The parts in the order they were added, which is their visual order.</summary>
    private readonly Visual?[] _visualChildren = new Visual?[PartCount];

    /// <summary>The increase repeat button placed after the thumb.</summary>
    private RepeatButton? _increaseButton;

    /// <summary>The decrease repeat button placed before the thumb.</summary>
    private RepeatButton? _decreaseButton;

    /// <summary>The range covered by one device-independent pixel of the track, from the last arrange.</summary>
    private double _density = double.NaN;

    /// <summary>The distance of the center of the thumb from the start of the track, from the last arrange.</summary>
    private double _thumbCenterOffset = double.NaN;

    /// <summary>The templated parent whose range properties the track is bound to.</summary>
    private DependencyObject? _boundTemplatedParent;

    /// <summary>Gets or sets the decrease repeat button placed before the thumb.</summary>
    /// <exception cref="NotSupportedException">The button is already the increase repeat button.</exception>
    public RepeatButton? DecreaseRepeatButton
    {
        get => _decreaseButton;
        set
        {
            if (value is not null && ReferenceEquals(_increaseButton, value))
            {
                throw new NotSupportedException(SameButtonsMessage);
            }

            UpdateComponent(_decreaseButton, value);
            _decreaseButton = value;
            if (_decreaseButton is null)
            {
                return;
            }

            Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Gets or sets the thumb that represents the current value.</summary>
    public Thumb? Thumb
    {
        get;
        set
        {
            UpdateComponent(field, value);
            field = value;
        }
    }

    /// <summary>Gets or sets the increase repeat button placed after the thumb.</summary>
    /// <exception cref="NotSupportedException">The button is already the decrease repeat button.</exception>
    public RepeatButton? IncreaseRepeatButton
    {
        get => _increaseButton;
        set
        {
            if (value is not null && ReferenceEquals(_decreaseButton, value))
            {
                throw new NotSupportedException(SameButtonsMessage);
            }

            UpdateComponent(_increaseButton, value);
            _increaseButton = value;
            if (_increaseButton is null)
            {
                return;
            }

            Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Gets or sets the direction along which the track lays out its parts.</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty)!; set => SetValue(OrientationProperty, value); }

    /// <summary>Gets or sets the lower bound of the range.</summary>
    public double Minimum { get => (double)GetValue(MinimumProperty)!; set => SetValue(MinimumProperty, value); }

    /// <summary>Gets or sets the upper bound of the range.</summary>
    public double Maximum { get => (double)GetValue(MaximumProperty)!; set => SetValue(MaximumProperty, value); }

    /// <summary>Gets or sets the current value, which positions the thumb within the range.</summary>
    public double Value { get => (double)GetValue(ValueProperty)!; set => SetValue(ValueProperty, value); }

    /// <summary>Gets or sets the size of the visible part of the content, which sets the thumb length; NaN gives the thumb its desired size, as for a slider.</summary>
    public double ViewportSize { get => (double)GetValue(ViewportSizeProperty)!; set => SetValue(ViewportSizeProperty, value); }

    /// <summary>Gets or sets a value indicating whether the value increases from right to left, or from top to bottom for a vertical track.</summary>
    public bool IsDirectionReversed { get => (bool)GetValue(IsDirectionReversedProperty)!; set => SetValue(IsDirectionReversedProperty, value); }

    /// <summary>Gets the number of parts the track holds.</summary>
    protected override int VisualChildrenCount
    {
        get
        {
            if (_visualChildren[0] is null)
            {
                return 0;
            }

            if (_visualChildren[1] is null)
            {
                return 1;
            }

            return _visualChildren[LastPartIndex] is null ? LastPartIndex : PartCount;
        }
    }

    /// <summary>Converts a point within the track into the value whose thumb would be centered on it.</summary>
    /// <param name="pt">The point relative to the track.</param>
    /// <returns>The value, limited to the range.</returns>
    public virtual double ValueFromPoint(Point pt)
    {
        var value = Orientation == Orientation.Horizontal
            ? Value + ValueFromDistance(pt.X - _thumbCenterOffset, pt.Y - (RenderSize.Height * Half))
            : Value + ValueFromDistance(pt.X - (RenderSize.Width * Half), pt.Y - _thumbCenterOffset);
        return Math.Max(Minimum, Math.Min(Maximum, value));
    }

    /// <summary>Converts a distance along the track into the change of value the thumb would make moving that far.</summary>
    /// <param name="horizontal">The horizontal distance.</param>
    /// <param name="vertical">The vertical distance.</param>
    /// <returns>The change of value, NaN before the track is arranged with room to move the thumb.</returns>
    public virtual double ValueFromDistance(double horizontal, double vertical)
    {
        var scale = IsDirectionReversed ? -1 : 1;
        return Orientation == Orientation.Horizontal ? scale * horizontal * _density : -1 * scale * vertical * _density;
    }

    /// <summary>Gets the part at an index in the order the parts were added.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The part.</returns>
    /// <exception cref="ArgumentOutOfRangeException">No part has the index.</exception>
    protected override Visual GetVisualChild(int index)
    {
        if ((uint)index >= PartCount || _visualChildren[index] is not { } child)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Specified index is out of range or child at index is null.");
        }

        return child;
    }

    /// <summary>Measures the thumb; along the axis of a scroll bar track, which shares the room of its viewport, the track wants no length.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size of the thumb, with no length along the axis when the track has a viewport size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        BindToTemplatedParent();
        var desiredSize = default(Size);
        if (Thumb is { } thumb)
        {
            thumb.Measure(availableSize);
            desiredSize = thumb.DesiredSize;
        }

        if (double.IsNaN(ViewportSize))
        {
            return desiredSize;
        }

        return Orientation == Orientation.Vertical ? new(desiredSize.Width, 0) : new(0, desiredSize.Height);
    }

    /// <summary>Places the decrease button, the thumb and the increase button along the track, by the value and the viewport size.</summary>
    /// <param name="arrangeSize">The size the track is given.</param>
    /// <returns>The same size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF names the parameter of Track.ArrangeOverride arrangeSize.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF names the parameter of Track.ArrangeOverride arrangeSize.")]
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var isVertical = Orientation == Orientation.Vertical;
        double decreaseButtonLength;
        double thumbLength;
        double increaseButtonLength;
        if (double.IsNaN(ViewportSize))
        {
            ComputeSliderLengths(arrangeSize, isVertical, out decreaseButtonLength, out thumbLength, out increaseButtonLength);
        }
        else if (!ComputeScrollBarLengths(arrangeSize, Math.Max(0, ViewportSize), isVertical, out decreaseButtonLength, out thumbLength, out increaseButtonLength))
        {
            return arrangeSize;
        }

        if (isVertical)
        {
            ArrangeVertical(arrangeSize, decreaseButtonLength, thumbLength, increaseButtonLength);
        }
        else
        {
            ArrangeHorizontal(arrangeSize, decreaseButtonLength, thumbLength, increaseButtonLength);
        }

        return arrangeSize;
    }

    /// <summary>Synchronizes the mouse when the track becomes enabled, so that the part under it knows.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != IsEnabledProperty || e.NewValue is not true)
        {
            return;
        }

        Input.Mouse.Synchronize();
    }

    /// <summary>Validates a viewport size: not negative, or NaN.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether the value is valid.</returns>
    private static bool IsValidViewport(object? value) => value is double size && (size >= 0 || double.IsNaN(size));

    /// <summary>Limits a part length to the track: negative becomes zero, and NaN or longer than the track becomes the track length.</summary>
    /// <param name="componentLength">The length of the part.</param>
    /// <param name="trackLength">The length of the track.</param>
    private static void CoerceLength(ref double componentLength, double trackLength)
    {
        if (componentLength < 0)
        {
            componentLength = 0;
        }
        else if (componentLength > trackLength || double.IsNaN(componentLength))
        {
            componentLength = trackLength;
        }
    }

    /// <summary>Gives a part a binding to a property of another object, unless the part has a value of its own.</summary>
    /// <param name="element">The part.</param>
    /// <param name="target">The property of the part.</param>
    /// <param name="source">The object the value comes from.</param>
    /// <param name="sourceProperty">The property of the object.</param>
    private static void BindChildToTemplatedParent(FrameworkElement? element, DependencyProperty target, DependencyObject source, DependencyProperty sourceProperty)
    {
        if (element?.HasNonDefaultValueSource(target) != false)
        {
            return;
        }

        _ = element.SetBinding(target, new Binding { Source = source, Path = new(sourceProperty) });
    }

    /// <summary>Arranges the parts of a vertical track: the increase button on top unless the direction is reversed.</summary>
    /// <param name="arrangeSize">The size of the track.</param>
    /// <param name="decreaseButtonLength">The length of the decrease button.</param>
    /// <param name="thumbLength">The length of the thumb.</param>
    /// <param name="increaseButtonLength">The length of the increase button.</param>
    private void ArrangeVertical(Size arrangeSize, double decreaseButtonLength, double thumbLength, double increaseButtonLength)
    {
        CoerceLength(ref decreaseButtonLength, arrangeSize.Height);
        CoerceLength(ref increaseButtonLength, arrangeSize.Height);
        CoerceLength(ref thumbLength, arrangeSize.Height);
        var reversed = IsDirectionReversed;
        IncreaseRepeatButton?.Arrange(new(0, reversed ? decreaseButtonLength + thumbLength : 0, arrangeSize.Width, increaseButtonLength));
        DecreaseRepeatButton?.Arrange(new(0, reversed ? 0 : increaseButtonLength + thumbLength, arrangeSize.Width, decreaseButtonLength));
        var thumbOffset = reversed ? decreaseButtonLength : increaseButtonLength;
        Thumb?.Arrange(new(0, thumbOffset, arrangeSize.Width, thumbLength));
        _thumbCenterOffset = thumbOffset + (thumbLength * Half);
    }

    /// <summary>Arranges the parts of a horizontal track: the decrease button on the left unless the direction is reversed.</summary>
    /// <param name="arrangeSize">The size of the track.</param>
    /// <param name="decreaseButtonLength">The length of the decrease button.</param>
    /// <param name="thumbLength">The length of the thumb.</param>
    /// <param name="increaseButtonLength">The length of the increase button.</param>
    private void ArrangeHorizontal(Size arrangeSize, double decreaseButtonLength, double thumbLength, double increaseButtonLength)
    {
        CoerceLength(ref decreaseButtonLength, arrangeSize.Width);
        CoerceLength(ref increaseButtonLength, arrangeSize.Width);
        CoerceLength(ref thumbLength, arrangeSize.Width);
        var reversed = IsDirectionReversed;
        DecreaseRepeatButton?.Arrange(new(reversed ? increaseButtonLength + thumbLength : 0, 0, decreaseButtonLength, arrangeSize.Height));
        IncreaseRepeatButton?.Arrange(new(reversed ? 0 : decreaseButtonLength + thumbLength, 0, increaseButtonLength, arrangeSize.Height));
        var thumbOffset = reversed ? increaseButtonLength : decreaseButtonLength;
        Thumb?.Arrange(new(thumbOffset, 0, thumbLength, arrangeSize.Height));
        _thumbCenterOffset = thumbOffset + (thumbLength * Half);
    }

    /// <summary>Computes the lengths of the parts of a slider track, whose thumb has its desired length.</summary>
    /// <param name="arrangeSize">The size of the track.</param>
    /// <param name="isVertical">Whether the track is vertical.</param>
    /// <param name="decreaseButtonLength">The length of the decrease button.</param>
    /// <param name="thumbLength">The length of the thumb.</param>
    /// <param name="increaseButtonLength">The length of the increase button.</param>
    private void ComputeSliderLengths(Size arrangeSize, bool isVertical, out double decreaseButtonLength, out double thumbLength, out double increaseButtonLength)
    {
        var min = Minimum;
        var range = Math.Max(0, Maximum - min);
        var offset = Math.Min(range, Value - min);
        double trackLength;
        if (isVertical)
        {
            trackLength = arrangeSize.Height;
            thumbLength = Thumb?.DesiredSize.Height ?? 0;
        }
        else
        {
            trackLength = arrangeSize.Width;
            thumbLength = Thumb?.DesiredSize.Width ?? 0;
        }

        CoerceLength(ref thumbLength, trackLength);
        var remainingTrackLength = trackLength - thumbLength;
        decreaseButtonLength = remainingTrackLength * offset / range;
        CoerceLength(ref decreaseButtonLength, remainingTrackLength);
        increaseButtonLength = remainingTrackLength - decreaseButtonLength;
        CoerceLength(ref increaseButtonLength, remainingTrackLength);
        _density = range / remainingTrackLength;
    }

    /// <summary>
    /// Computes the lengths of the parts of a scroll bar track, whose thumb shows the share of the viewport in the extent and is never
    /// shorter than half a scroll bar button. A track with nothing to scroll, or too short for its thumb, hides itself and is not arranged.
    /// </summary>
    /// <param name="arrangeSize">The size of the track.</param>
    /// <param name="viewportSize">The viewport size.</param>
    /// <param name="isVertical">Whether the track is vertical.</param>
    /// <param name="decreaseButtonLength">The length of the decrease button.</param>
    /// <param name="thumbLength">The length of the thumb.</param>
    /// <param name="increaseButtonLength">The length of the increase button.</param>
    /// <returns>Whether the parts are to be arranged.</returns>
    private bool ComputeScrollBarLengths(Size arrangeSize, double viewportSize, bool isVertical, out double decreaseButtonLength, out double thumbLength, out double increaseButtonLength)
    {
        var min = Minimum;
        var range = Math.Max(0, Maximum - min);
        var offset = Math.Min(range, Value - min);
        var extent = Math.Max(0, range) + viewportSize;
        var trackLength = isVertical ? arrangeSize.Height : arrangeSize.Width;
        var thumbMinLength = Math.Floor(ScrollBarButtonLength(isVertical) * Half);
        thumbLength = trackLength * viewportSize / extent;
        CoerceLength(ref thumbLength, trackLength);
        thumbLength = Math.Max(thumbMinLength, thumbLength);
        var notEnoughContentToScroll = ScrollDoubleUtil.LessThanOrClose(range, 0);
        var thumbLongerThanTrack = thumbLength > trackLength;
        if (notEnoughContentToScroll || thumbLongerThanTrack)
        {
            if (Visibility != Visibility.Hidden)
            {
                Visibility = Visibility.Hidden;
            }

            _thumbCenterOffset = double.NaN;
            _density = double.NaN;
            decreaseButtonLength = 0;
            increaseButtonLength = 0;
            return false;
        }

        if (Visibility != Visibility.Visible)
        {
            Visibility = Visibility.Visible;
        }

        var remainingTrackLength = trackLength - thumbLength;
        decreaseButtonLength = remainingTrackLength * offset / range;
        CoerceLength(ref decreaseButtonLength, remainingTrackLength);
        increaseButtonLength = remainingTrackLength - decreaseButtonLength;
        CoerceLength(ref increaseButtonLength, remainingTrackLength);
        _density = range / remainingTrackLength;
        return true;
    }

    /// <summary>Gets the length of a scroll bar button along the track, from the resources or the system parameters.</summary>
    /// <param name="isVertical">Whether the track is vertical.</param>
    /// <returns>The length of a button.</returns>
    private double ScrollBarButtonLength(bool isVertical)
    {
        if (isVertical)
        {
            return TryFindResource(SystemParameters.VerticalScrollBarButtonHeightKey) is double height ? height : SystemParameters.VerticalScrollBarButtonHeight;
        }

        return TryFindResource(SystemParameters.HorizontalScrollBarButtonWidthKey) is double width ? width : SystemParameters.HorizontalScrollBarButtonWidth;
    }

    /// <summary>Puts a part in the place of another, keeping the visual order of the parts that stay, and asks for a new layout.</summary>
    /// <param name="oldValue">The part that goes.</param>
    /// <param name="newValue">The part that comes.</param>
    private void UpdateComponent(Visual? oldValue, Visual? newValue)
    {
        if (ReferenceEquals(oldValue, newValue))
        {
            return;
        }

        if (oldValue is not null)
        {
            RemoveVisualChild(oldValue);
        }

        // The parts stay packed at the start of the array: the old part's slot is closed and the new part goes last.
        var itemIndex = 0;
        var nullIndex = 0;
        while (nullIndex < PartCount && _visualChildren[nullIndex] is not null)
        {
            nullIndex++;
        }

        while (itemIndex < LastPartIndex && !ReferenceEquals(_visualChildren[itemIndex], oldValue))
        {
            itemIndex++;
        }

        nullIndex--;
        if (itemIndex < nullIndex)
        {
            Array.Copy(_visualChildren, itemIndex + 1, _visualChildren, itemIndex, nullIndex - itemIndex);
            _visualChildren[nullIndex] = newValue;
        }
        else
        {
            _visualChildren[itemIndex] = newValue;
        }

        if (newValue is not null)
        {
            AddVisualChild(newValue);
        }

        InvalidateMeasure();
        InvalidateArrange();
    }

    /// <summary>
    /// Binds the range of a track in a template to its templated range control, as WPF does before it applies the template of the
    /// track: minimum, maximum and value, and the viewport size and orientation of a scroll bar or the orientation, direction and
    /// repeat timing of a slider. A property the track already has a value for keeps it.
    /// </summary>
    private void BindToTemplatedParent()
    {
        if (TemplatedParent is not RangeBase rangeBase || ReferenceEquals(_boundTemplatedParent, rangeBase))
        {
            return;
        }

        _boundTemplatedParent = rangeBase;
        BindToTemplatedParent(MinimumProperty, RangeBase.MinimumProperty);
        BindToTemplatedParent(MaximumProperty, RangeBase.MaximumProperty);
        BindToTemplatedParent(ValueProperty, RangeBase.ValueProperty);
        if (rangeBase is ScrollBar)
        {
            BindToTemplatedParent(ViewportSizeProperty, ScrollBar.ViewportSizeProperty);
            BindToTemplatedParent(OrientationProperty, ScrollBar.OrientationProperty);
            return;
        }

        if (rangeBase is not Slider)
        {
            return;
        }

        BindToTemplatedParent(OrientationProperty, Slider.OrientationProperty);
        BindToTemplatedParent(IsDirectionReversedProperty, Slider.IsDirectionReversedProperty);
        BindChildToTemplatedParent(DecreaseRepeatButton, RepeatButton.DelayProperty, rangeBase, Slider.DelayProperty);
        BindChildToTemplatedParent(DecreaseRepeatButton, RepeatButton.IntervalProperty, rangeBase, Slider.IntervalProperty);
        BindChildToTemplatedParent(IncreaseRepeatButton, RepeatButton.DelayProperty, rangeBase, Slider.DelayProperty);
        BindChildToTemplatedParent(IncreaseRepeatButton, RepeatButton.IntervalProperty, rangeBase, Slider.IntervalProperty);
    }

    /// <summary>Binds a property of the track to a property of its templated parent, unless the track has a value of its own.</summary>
    /// <param name="target">The property of the track.</param>
    /// <param name="source">The property of the templated parent.</param>
    private void BindToTemplatedParent(DependencyProperty target, DependencyProperty source)
    {
        if (HasNonDefaultValueSource(target))
        {
            return;
        }

        _ = SetBinding(target, new Binding { RelativeSource = RelativeSource.TemplatedParent, Path = new(source) });
    }
}
