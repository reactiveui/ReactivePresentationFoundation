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
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectionEndChanged, CoerceSelectionEnd),
        IsValidDoubleValue);

    /// <summary>Identifies the start of the selection range.</summary>
    public static readonly DependencyProperty SelectionStartProperty = DependencyProperty.Register(
        nameof(SelectionStart),
        typeof(double),
        typeof(Slider),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectionStartChanged, CoerceSelectionStart),
        IsValidDoubleValue);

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

    /// <summary>Decreases the value by the large change, to the previous tick when ticks are in use.</summary>
    protected virtual void OnDecreaseLarge() => MoveToNextTick(-LargeChange);

    /// <summary>Decreases the value by the small change.</summary>
    protected virtual void OnDecreaseSmall() => MoveToNextTick(-SmallChange);

    /// <summary>Increases the value by the large change.</summary>
    protected virtual void OnIncreaseLarge() => MoveToNextTick(LargeChange);

    /// <summary>Increases the value by the small change.</summary>
    protected virtual void OnIncreaseSmall() => MoveToNextTick(SmallChange);

    /// <summary>Moves the value to the maximum.</summary>
    protected virtual void OnMaximizeValue() => SetCurrentValue(ValueProperty, Maximum);

    /// <summary>Moves the value to the minimum.</summary>
    protected virtual void OnMinimizeValue() => SetCurrentValue(ValueProperty, Minimum);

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
    /// <param name="value">The requested value.</param>
    /// <returns>The coerced value.</returns>
    [SuppressMessage("Performance", "CA1859", Justification = "The method is a CoerceValueCallback and must return object.")]
    private static object CoerceSelectionStart(DependencyObject d, object value)
    {
        var slider = (Slider)d;
        var selection = (double)value;
        if (selection < slider.Minimum)
        {
            return slider.Minimum;
        }

        return selection > slider.Maximum ? slider.Maximum : value;
    }

    /// <summary>Coerces the selection end into the range from the selection start to the maximum.</summary>
    /// <param name="d">The slider.</param>
    /// <param name="value">The requested value.</param>
    /// <returns>The coerced value.</returns>
    [SuppressMessage("Performance", "CA1859", Justification = "The method is a CoerceValueCallback and must return object.")]
    private static object CoerceSelectionEnd(DependencyObject d, object value)
    {
        var slider = (Slider)d;
        var selection = (double)value;
        if (selection < slider.SelectionStart)
        {
            return slider.SelectionStart;
        }

        return selection > slider.Maximum ? slider.Maximum : value;
    }

    /// <summary>Coerces the selection end and sizes the selection range element again after the selection start changes.</summary>
    /// <param name="d">The slider.</param>
    /// <param name="e">The change data.</param>
    private static void OnSelectionStartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var slider = (Slider)d;
        slider.CoerceValue(SelectionEndProperty);
        slider.UpdateSelectionRangeElementPositionAndSize();
    }

    /// <summary>Sizes the selection range element again after the selection end changes.</summary>
    /// <param name="d">The slider.</param>
    /// <param name="e">The change data.</param>
    private static void OnSelectionEndChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((Slider)d).UpdateSelectionRangeElementPositionAndSize();

    /// <summary>Finds the two explicit ticks around a value.</summary>
    /// <param name="ticks">The ticks.</param>
    /// <param name="value">The value.</param>
    /// <param name="previous">The nearest tick below the value, starting at the lower boundary.</param>
    /// <param name="next">The nearest tick above the value, starting at the upper boundary.</param>
    /// <returns>Whether no tick lies on the value.</returns>
    private static bool TryFindSurroundingTicks(DoubleCollection ticks, double value, ref double previous, ref double next)
    {
        foreach (var tick in ticks)
        {
            if (LayoutTransformMath.AreClose(tick, value))
            {
                return false;
            }

            if (LayoutTransformMath.LessThan(tick, value) && !LayoutTransformMath.LessThanOrClose(tick, previous))
            {
                previous = tick;
            }
            else if (!LayoutTransformMath.LessThanOrClose(tick, value) && LayoutTransformMath.LessThan(tick, next))
            {
                next = tick;
            }
        }

        return true;
    }

    /// <summary>Finds the explicit tick next to a value in a direction.</summary>
    /// <param name="ticks">The ticks.</param>
    /// <param name="value">The value.</param>
    /// <param name="next">The value after snapping.</param>
    /// <param name="greaterThan">Whether the search goes up.</param>
    /// <returns>The tick, or <paramref name="next"/> when none is found.</returns>
    private static double FindNeighborExplicitTick(DoubleCollection ticks, double value, double next, bool greaterThan)
    {
        var unmoved = LayoutTransformMath.AreClose(next, value);
        foreach (var tick in ticks)
        {
            var above = greaterThan && !LayoutTransformMath.LessThanOrClose(tick, value) && (LayoutTransformMath.LessThan(tick, next) || unmoved);
            var below = !greaterThan && LayoutTransformMath.LessThan(tick, value) && (!LayoutTransformMath.LessThanOrClose(tick, next) || unmoved);
            if (above || below)
            {
                next = tick;
                unmoved = false;
            }
        }

        return next;
    }

    /// <summary>Gets the ticks of the slider when the application gave it some.</summary>
    /// <returns>The ticks, or null while the slider has the default ticks.</returns>
    private DoubleCollection? GetExplicitTicks() =>
        DependencyPropertyHelper.GetValueSource(this, TicksProperty).BaseValueSource != BaseValueSource.Default ? Ticks : null;

    /// <summary>Moves a value to the tick before or after it, whichever is nearer, when the slider snaps to ticks.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The value on the nearest tick, or the value itself.</returns>
    private double SnapToTick(double value)
    {
        if (!IsSnapToTickEnabled)
        {
            return value;
        }

        var previous = Minimum;
        var next = Maximum;
        if (GetExplicitTicks() is { Count: > 0 } ticks)
        {
            if (!TryFindSurroundingTicks(ticks, value, ref previous, ref next))
            {
                return value;
            }
        }
        else if (TickFrequency > 0)
        {
            previous = Minimum + (Math.Round((value - Minimum) / TickFrequency) * TickFrequency);
            next = Math.Min(Maximum, previous + TickFrequency);
        }

        return LayoutTransformMath.GreaterThanOrClose(value, (previous + next) * Half) ? next : previous;
    }

    /// <summary>Moves the value one step in a direction, to the next tick when ticks are in use.</summary>
    /// <param name="direction">The signed step.</param>
    private void MoveToNextTick(double direction)
    {
        if (LayoutTransformMath.IsZero(direction))
        {
            return;
        }

        var value = Value;
        var next = SnapToTick(Math.Max(Minimum, Math.Min(Maximum, value + direction)));
        var greaterThan = direction > 0;
        var atEnd = LayoutTransformMath.AreClose(value, greaterThan ? Maximum : Minimum);
        if (LayoutTransformMath.AreClose(next, value) && !atEnd)
        {
            next = FindNeighborTick(value, next, greaterThan);
        }

        if (LayoutTransformMath.AreClose(next, value))
        {
            return;
        }

        SetCurrentValue(ValueProperty, next);
    }

    /// <summary>Finds the tick next to a value in a direction, when snapping did not move the value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="next">The value after snapping.</param>
    /// <param name="greaterThan">Whether the search goes up.</param>
    /// <returns>The tick, or <paramref name="next"/> when none is found.</returns>
    private double FindNeighborTick(double value, double next, bool greaterThan)
    {
        if (GetExplicitTicks() is { Count: > 0 } ticks)
        {
            return FindNeighborExplicitTick(ticks, value, next, greaterThan);
        }

        if (TickFrequency <= 0)
        {
            return next;
        }

        var tickNumber = Math.Round((value - Minimum) / TickFrequency) + (greaterThan ? 1.0 : -1.0);
        return Minimum + (tickNumber * TickFrequency);
    }
}
