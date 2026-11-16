// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Edits a numeric range value with the keyboard and pointer.</summary>
public partial class Slider : Primitives.RangeBase
{
    /// <summary>Identifies the slider axis.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(Slider), new(Orientation.Horizontal));

    /// <summary>Identifies reversed value direction.</summary>
    public static readonly DependencyProperty IsDirectionReversedProperty = DependencyProperty.Register(nameof(IsDirectionReversed), typeof(bool), typeof(Slider), new(false));

    /// <summary>Identifies moving directly to a track click.</summary>
    public static readonly DependencyProperty IsMoveToPointEnabledProperty = DependencyProperty.Register(nameof(IsMoveToPointEnabled), typeof(bool), typeof(Slider), new(false));

    /// <summary>The thumb extent along the slider axis.</summary>
    private const double ThumbExtent = 12;

    /// <summary>The preferred track extent.</summary>
    private const double TrackExtent = 100;

    /// <summary>The preferred cross-axis extent.</summary>
    private const double CrossExtent = 20;

    /// <summary>The visible track thickness.</summary>
    private const double TrackThickness = 4;

    /// <summary>The midpoint multiplier.</summary>
    private const double Half = 0.5;

    /// <summary>The default upper range boundary.</summary>
    private const double DefaultMaximum = 10;

    /// <summary>The default track fill brush.</summary>
    private static readonly SolidColorBrush DefaultTrack = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#E6E6E6"));

    /// <summary>The default thumb fill brush, independent of the text foreground.</summary>
    private static readonly SolidColorBrush DefaultThumb = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#C0C0C0"));

    /// <summary>The default track and thumb outline brush.</summary>
    private static readonly SolidColorBrush DefaultBorder = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#808080"));

    /// <summary>Stores whether a pressed thumb is being dragged.</summary>
    private bool _isDragging;

    /// <summary>Preserves the pointer's offset from the thumb center.</summary>
    private double _dragOffset;

    /// <summary>Initializes slider defaults.</summary>
    static Slider()
    {
        MaximumProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(DefaultMaximum));
        SmallChangeProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(1.0));
        FocusableProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(true));
        BackgroundProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(DefaultTrack));
        RegisterCommands();
    }

    /// <summary>Gets or sets the slider axis.</summary>
    public Orientation Orientation { get => (Orientation?)GetValue(OrientationProperty) ?? Orientation.Horizontal; set => SetValue(OrientationProperty, value); }

    /// <summary>Gets or sets whether the increasing direction is reversed.</summary>
    public bool IsDirectionReversed { get => (bool?)GetValue(IsDirectionReversedProperty) ?? false; set => SetValue(IsDirectionReversedProperty, value); }

    /// <summary>Gets or sets whether track clicks move directly to the pointer.</summary>
    public bool IsMoveToPointEnabled { get => (bool?)GetValue(IsMoveToPointEnabledProperty) ?? false; set => SetValue(IsMoveToPointEnabledProperty, value); }

    /// <summary>Updates the value while preserving its binding expression.</summary>
    /// <param name="position">The element-local pointer position.</param>
    internal void SetValueFromPoint(Point position)
    {
        if (!IsEnabled)
        {
            return;
        }

        var extent = Orientation == Orientation.Horizontal ? RenderSize.Width : RenderSize.Height;
        var coordinate = Orientation == Orientation.Horizontal ? position.X : position.Y;
        var fraction = extent > ThumbExtent ? Math.Clamp((coordinate - (ThumbExtent * Half)) / (extent - ThumbExtent), 0, 1) : 0;
        if ((Orientation == Orientation.Vertical) != IsDirectionReversed)
        {
            fraction = 1 - fraction;
        }

        SetCurrentValue(ValueProperty, Minimum + ((Maximum - Minimum) * fraction));
    }

    /// <summary>Creates the automation peer for this slider.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.SliderAutomationPeer(this);

    /// <summary>Measures the default track and thumb.</summary>
    /// <param name="constraint">The available space.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Template is not null)
        {
            return base.MeasureOverride(constraint);
        }

        return Orientation == Orientation.Horizontal ? new(TrackExtent, CrossExtent) : new(CrossExtent, TrackExtent);
    }

    /// <summary>Changes the value using directional keys and range endpoints.</summary>
    /// <param name="e">The key event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        var direction = IsDirectionReversed ? -1 : 1;

        // A mirrored horizontal slider is inverted for the left and right keys, as Slider.IsInverted does.
        var horizontal = IsDirectionReversed != (FlowDirection == FlowDirection.RightToLeft) ? -1 : 1;
        var value = e.Key switch
        {
            Input.Key.Right => Value + (SmallChange * horizontal),
            Input.Key.Up => Value + (SmallChange * direction),
            Input.Key.Left => Value - (SmallChange * horizontal),
            Input.Key.Down => Value - (SmallChange * direction),
            Input.Key.PageUp => Value + (LargeChange * direction),
            Input.Key.PageDown => Value - (LargeChange * direction),
            Input.Key.Home => Minimum,
            Input.Key.End => Maximum,
            _ => double.NaN,
        };
        if (double.IsNaN(value))
        {
            return;
        }

        SetCurrentValue(ValueProperty, Math.Clamp(value, Minimum, Maximum));
        e.Handled = true;
    }

    /// <summary>Moves by a page increment or directly to a clicked point.</summary>
    /// <param name="position">The local pointer position.</param>
    protected override void OnPointerPressed(Point position)
    {
        base.OnPointerPressed(position);
        if (IsMoveToPointEnabled)
        {
            SetValueFromPoint(position);
            _isDragging = true;
            _dragOffset = 0;
            return;
        }

        var coordinate = Orientation == Orientation.Horizontal ? position.X : position.Y;
        var center = ThumbCenter();
        if (Math.Abs(coordinate - center) <= ThumbExtent * Half)
        {
            _isDragging = true;
            _dragOffset = coordinate - center;
            return;
        }

        var direction = coordinate > center ? 1 : -1;
        if ((Orientation == Orientation.Vertical) != IsDirectionReversed)
        {
            direction = -direction;
        }

        SetCurrentValue(ValueProperty, Math.Clamp(Value + (LargeChange * direction), Minimum, Maximum));
    }

    /// <summary>Moves a pressed thumb with the captured pointer.</summary>
    /// <param name="position">The local pointer position.</param>
    protected override void OnPointerMoved(Point position)
    {
        base.OnPointerMoved(position);
        if (!_isDragging)
        {
            return;
        }

        var adjusted = Orientation == Orientation.Horizontal ? new Point(position.X - _dragOffset, position.Y) : new Point(position.X, position.Y - _dragOffset);
        SetValueFromPoint(adjusted);
    }

    /// <summary>Ends a pointer drag.</summary>
    /// <param name="position">The local pointer position.</param>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        _isDragging = false;
        _dragOffset = 0;
    }

    /// <summary>Draws the track and thumb at the effective value.</summary>
    /// <param name="drawingContext">The retained drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        var center = ThumbCenter();
        var horizontal = Orientation == Orientation.Horizontal;
        var track = horizontal
            ? new Rect(ThumbExtent * Half, Math.Max(0, (RenderSize.Height - TrackThickness) * Half), Math.Max(0, RenderSize.Width - ThumbExtent), TrackThickness)
            : new Rect(Math.Max(0, (RenderSize.Width - TrackThickness) * Half), ThumbExtent * Half, TrackThickness, Math.Max(0, RenderSize.Height - ThumbExtent));
        var thumb = horizontal
            ? new Rect(center - (ThumbExtent * Half), 0, Math.Min(ThumbExtent, RenderSize.Width), RenderSize.Height)
            : new Rect(0, center - (ThumbExtent * Half), RenderSize.Width, Math.Min(ThumbExtent, RenderSize.Height));
        drawingContext.DrawRectangle(Background, new(DefaultBorder, 1), track);
        drawingContext.DrawRectangle(DefaultThumb, new(DefaultBorder, 1), thumb);
    }

    /// <summary>Computes the thumb center along the slider axis.</summary>
    /// <returns>The axis coordinate.</returns>
    private double ThumbCenter()
    {
        var fraction = Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;
        if ((Orientation == Orientation.Vertical) != IsDirectionReversed)
        {
            fraction = 1 - fraction;
        }

        var extent = Orientation == Orientation.Horizontal ? RenderSize.Width : RenderSize.Height;
        return (Math.Min(ThumbExtent, extent) * Half) + (Math.Max(0, extent - ThumbExtent) * fraction);
    }
}
