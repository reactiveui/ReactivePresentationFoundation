// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Slider selection, tick, tooltip and command members matching the WPF surface.</summary>
public partial class Slider
{
    /// <summary>Identifies the automatic tooltip placement.</summary>
    public static readonly DependencyProperty AutoToolTipPlacementProperty = DependencyProperty.Register(
        nameof(AutoToolTipPlacement),
        typeof(AutoToolTipPlacement),
        typeof(Slider),
        new(AutoToolTipPlacement.None),
        static value => value is AutoToolTipPlacement.None or AutoToolTipPlacement.TopLeft or AutoToolTipPlacement.BottomRight);

    /// <summary>Identifies the number of decimal digits shown by the automatic tooltip.</summary>
    public static readonly DependencyProperty AutoToolTipPrecisionProperty = DependencyProperty.Register(
        nameof(AutoToolTipPrecision),
        typeof(int),
        typeof(Slider),
        new(0),
        static value => value is int precision && precision >= 0);

    /// <summary>Identifies the delay before a repeated command starts.</summary>
    public static readonly DependencyProperty DelayProperty = RepeatButton.DelayProperty.AddOwner(typeof(Slider));

    /// <summary>Identifies the interval between repeated commands.</summary>
    public static readonly DependencyProperty IntervalProperty = RepeatButton.IntervalProperty.AddOwner(typeof(Slider));

    /// <summary>Identifies whether the selection range is shown.</summary>
    public static readonly DependencyProperty IsSelectionRangeEnabledProperty = DependencyProperty.Register(
        nameof(IsSelectionRangeEnabled),
        typeof(bool),
        typeof(Slider),
        new(false));

    /// <summary>Identifies whether values snap to ticks.</summary>
    public static readonly DependencyProperty IsSnapToTickEnabledProperty = DependencyProperty.Register(
        nameof(IsSnapToTickEnabled),
        typeof(bool),
        typeof(Slider),
        new(false));

    /// <summary>Identifies the end of the selection range.</summary>
    public static readonly DependencyProperty SelectionEndProperty = DependencyProperty.Register(
        nameof(SelectionEnd),
        typeof(double),
        typeof(Slider),
        new(0.0, null, CoerceSelectionEnd));

    /// <summary>Identifies the start of the selection range.</summary>
    public static readonly DependencyProperty SelectionStartProperty = DependencyProperty.Register(
        nameof(SelectionStart),
        typeof(double),
        typeof(Slider),
        new(0.0, OnSelectionStartChanged, CoerceSelectionStart));

    /// <summary>Identifies the distance between automatic ticks.</summary>
    public static readonly DependencyProperty TickFrequencyProperty = DependencyProperty.Register(
        nameof(TickFrequency),
        typeof(double),
        typeof(Slider),
        new(1.0),
        static value => value is double frequency && double.IsFinite(frequency) && frequency > 0);

    /// <summary>Identifies where ticks are shown.</summary>
    public static readonly DependencyProperty TickPlacementProperty = DependencyProperty.Register(
        nameof(TickPlacement),
        typeof(TickPlacement),
        typeof(Slider),
        new(TickPlacement.None),
        static value => value is >= TickPlacement.None and <= TickPlacement.Both);

    /// <summary>Identifies the explicit tick positions.</summary>
    public static readonly DependencyProperty TicksProperty = DependencyProperty.Register(
        nameof(Ticks),
        typeof(DoubleCollection),
        typeof(Slider),
        new(new DoubleCollection()));

    /// <summary>Gets the command that decreases the value by the large change.</summary>
    public static RoutedCommand DecreaseLarge { get; } = new(nameof(DecreaseLarge), typeof(Slider));

    /// <summary>Gets the command that decreases the value by the small change.</summary>
    public static RoutedCommand DecreaseSmall { get; } = new(nameof(DecreaseSmall), typeof(Slider));

    /// <summary>Gets the command that increases the value by the large change.</summary>
    public static RoutedCommand IncreaseLarge { get; } = new(nameof(IncreaseLarge), typeof(Slider));

    /// <summary>Gets the command that increases the value by the small change.</summary>
    public static RoutedCommand IncreaseSmall { get; } = new(nameof(IncreaseSmall), typeof(Slider));

    /// <summary>Gets the command that moves the value to the maximum.</summary>
    public static RoutedCommand MaximizeValue { get; } = new(nameof(MaximizeValue), typeof(Slider));

    /// <summary>Gets the command that moves the value to the minimum.</summary>
    public static RoutedCommand MinimizeValue { get; } = new(nameof(MinimizeValue), typeof(Slider));

    /// <summary>Gets or sets where an automatic tooltip is shown while dragging.</summary>
    public AutoToolTipPlacement AutoToolTipPlacement { get => (AutoToolTipPlacement)GetValue(AutoToolTipPlacementProperty)!; set => SetValue(AutoToolTipPlacementProperty, value); }

    /// <summary>Gets or sets the decimal digits shown by the automatic tooltip.</summary>
    public int AutoToolTipPrecision { get => (int)GetValue(AutoToolTipPrecisionProperty)!; set => SetValue(AutoToolTipPrecisionProperty, value); }

    /// <summary>Gets or sets the delay in milliseconds before a repeated command starts.</summary>
    public int Delay { get => (int)GetValue(DelayProperty)!; set => SetValue(DelayProperty, value); }

    /// <summary>Gets or sets the interval in milliseconds between repeated commands.</summary>
    public int Interval { get => (int)GetValue(IntervalProperty)!; set => SetValue(IntervalProperty, value); }

    /// <summary>Gets or sets whether the selection range is shown.</summary>
    public bool IsSelectionRangeEnabled { get => (bool)GetValue(IsSelectionRangeEnabledProperty)!; set => SetValue(IsSelectionRangeEnabledProperty, value); }

    /// <summary>Gets or sets whether the value snaps to tick marks.</summary>
    public bool IsSnapToTickEnabled { get => (bool)GetValue(IsSnapToTickEnabledProperty)!; set => SetValue(IsSnapToTickEnabledProperty, value); }

    /// <summary>Gets or sets the end of the selection range.</summary>
    public double SelectionEnd { get => (double)GetValue(SelectionEndProperty)!; set => SetValue(SelectionEndProperty, value); }

    /// <summary>Gets or sets the start of the selection range.</summary>
    public double SelectionStart { get => (double)GetValue(SelectionStartProperty)!; set => SetValue(SelectionStartProperty, value); }

    /// <summary>Gets or sets the distance between automatic tick marks.</summary>
    public double TickFrequency { get => (double)GetValue(TickFrequencyProperty)!; set => SetValue(TickFrequencyProperty, value); }

    /// <summary>Gets or sets where tick marks are shown.</summary>
    public TickPlacement TickPlacement { get => (TickPlacement)GetValue(TickPlacementProperty)!; set => SetValue(TickPlacementProperty, value); }

    /// <summary>Gets or sets the explicit tick positions.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "WPF declares Ticks as a settable DoubleCollection dependency property.")]
    public DoubleCollection Ticks { get => (DoubleCollection)GetValue(TicksProperty)!; set => SetValue(TicksProperty, value); }

    /// <summary>Decreases the value by the large change.</summary>
    protected virtual void OnDecreaseLarge() => MoveBy(-LargeChange);

    /// <summary>Decreases the value by the small change.</summary>
    protected virtual void OnDecreaseSmall() => MoveBy(-SmallChange);

    /// <summary>Increases the value by the large change.</summary>
    protected virtual void OnIncreaseLarge() => MoveBy(LargeChange);

    /// <summary>Increases the value by the small change.</summary>
    protected virtual void OnIncreaseSmall() => MoveBy(SmallChange);

    /// <summary>Moves the value to the maximum.</summary>
    protected virtual void OnMaximizeValue() => SetCurrentValue(ValueProperty, Maximum);

    /// <summary>Moves the value to the minimum.</summary>
    protected virtual void OnMinimizeValue() => SetCurrentValue(ValueProperty, Minimum);

    /// <summary>Ends a thumb drag.</summary>
    /// <param name="e">The drag event data.</param>
    protected virtual void OnThumbDragCompleted(DragCompletedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _isDragging = false;
    }

    /// <summary>Moves the value by a thumb drag distance.</summary>
    /// <param name="e">The drag event data.</param>
    protected virtual void OnThumbDragDelta(DragDeltaEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        var horizontal = Orientation == Orientation.Horizontal;
        var extent = (horizontal ? RenderSize.Width : RenderSize.Height) - ThumbExtent;
        if (extent <= 0)
        {
            return;
        }

        var change = horizontal ? e.HorizontalChange : e.VerticalChange;
        if ((Orientation == Orientation.Vertical) != IsDirectionReversed)
        {
            change = -change;
        }

        MoveBy(change / extent * (Maximum - Minimum), false);
    }

    /// <summary>Begins a thumb drag.</summary>
    /// <param name="e">The drag event data.</param>
    protected virtual void OnThumbDragStarted(DragStartedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _isDragging = true;
    }

    /// <summary>Registers the class command bindings.</summary>
    private static void RegisterCommands()
    {
        Register(IncreaseLarge, static slider => slider.OnIncreaseLarge());
        Register(IncreaseSmall, static slider => slider.OnIncreaseSmall());
        Register(DecreaseLarge, static slider => slider.OnDecreaseLarge());
        Register(DecreaseSmall, static slider => slider.OnDecreaseSmall());
        Register(MaximizeValue, static slider => slider.OnMaximizeValue());
        Register(MinimizeValue, static slider => slider.OnMinimizeValue());
    }

    /// <summary>Registers one class command binding.</summary>
    /// <param name="command">The command.</param>
    /// <param name="action">The action to run on the slider.</param>
    private static void Register(RoutedCommand command, Action<Slider> action) =>
        CommandManager.RegisterClassCommandBinding(typeof(Slider), new(command, (sender, _) => action((Slider)sender)));

    /// <summary>Coerces the selection start into the range.</summary>
    /// <param name="d">The slider.</param>
    /// <param name="baseValue">The requested value.</param>
    /// <returns>The coerced value.</returns>
    [SuppressMessage("Performance", "CA1859", Justification = "The method is a CoerceValueCallback and must return object.")]
    private static object CoerceSelectionStart(DependencyObject d, object baseValue)
    {
        var slider = (Slider)d;
        var value = (double)baseValue;
        return Math.Clamp(value, slider.Minimum, Math.Max(slider.Minimum, slider.Maximum));
    }

    /// <summary>Coerces the selection end into the range.</summary>
    /// <param name="d">The slider.</param>
    /// <param name="baseValue">The requested value.</param>
    /// <returns>The coerced value.</returns>
    [SuppressMessage("Performance", "CA1859", Justification = "The method is a CoerceValueCallback and must return object.")]
    private static object CoerceSelectionEnd(DependencyObject d, object baseValue)
    {
        var slider = (Slider)d;
        var value = (double)baseValue;
        var start = slider.SelectionStart;
        return Math.Clamp(value, start, Math.Max(start, slider.Maximum));
    }

    /// <summary>Re-evaluates the selection end after the start changes.</summary>
    /// <param name="d">The slider.</param>
    /// <param name="e">The change data.</param>
    private static void OnSelectionStartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        d.CoerceValue(SelectionEndProperty);

    /// <summary>Tracks the nearest candidate tick.</summary>
    /// <param name="candidate">The candidate tick.</param>
    /// <param name="value">The target value.</param>
    /// <param name="best">The best tick so far.</param>
    /// <param name="distance">The best distance so far.</param>
    private static void Nearest(double candidate, double value, ref double best, ref double distance)
    {
        var gap = Math.Abs(candidate - value);
        if (gap >= distance)
        {
            return;
        }

        distance = gap;
        best = candidate;
    }

    /// <summary>Moves the value by an amount, snapping to ticks when enabled.</summary>
    /// <param name="delta">The signed amount.</param>
    /// <param name="snap">Whether snapping is allowed.</param>
    private void MoveBy(double delta, bool snap = true)
    {
        var value = Value + delta;
        if (snap && IsSnapToTickEnabled)
        {
            value = SnapToTick(value);
        }

        SetCurrentValue(ValueProperty, Math.Clamp(value, Minimum, Maximum));
    }

    /// <summary>Finds the tick nearest to a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The nearest tick, or the value when no ticks exist.</returns>
    private double SnapToTick(double value)
    {
        var best = value;
        var distance = double.MaxValue;
        var ticks = Ticks;
        if (ticks is { Count: > 0 })
        {
            foreach (var tick in ticks)
            {
                Nearest(tick, value, ref best, ref distance);
            }

            return best;
        }

        var steps = Math.Round((value - Minimum) / TickFrequency);
        return Math.Clamp(Minimum + (steps * TickFrequency), Minimum, Maximum);
    }
}
