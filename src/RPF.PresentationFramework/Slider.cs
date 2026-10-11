// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Slider.cs.
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Edits a numeric range value with a thumb that slides along a track, and with the keyboard.</summary>
[TemplatePart(Name = TrackName, Type = typeof(Track))]
[TemplatePart(Name = SelectionRangeElementName, Type = typeof(FrameworkElement))]
public partial class Slider : RangeBase
{
    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(Slider),
        new FrameworkPropertyMetadata(Orientation.Horizontal),
        ScrollBar.IsValidOrientation);

    /// <summary>Identifies the <see cref="IsDirectionReversed"/> dependency property.</summary>
    public static readonly DependencyProperty IsDirectionReversedProperty = DependencyProperty.Register(
        nameof(IsDirectionReversed),
        typeof(bool),
        typeof(Slider),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsMoveToPointEnabled"/> dependency property.</summary>
    public static readonly DependencyProperty IsMoveToPointEnabledProperty = DependencyProperty.Register(
        nameof(IsMoveToPointEnabled),
        typeof(bool),
        typeof(Slider),
        new FrameworkPropertyMetadata(false));

    /// <summary>The name of the track of the template.</summary>
    private const string TrackName = "PART_Track";

    /// <summary>The name of the element of the template that shows the selection range.</summary>
    private const string SelectionRangeElementName = "PART_SelectionRange";

    /// <summary>The name of the element of the template that shows the range up to the value.</summary>
    private const string SelectedRangeElementName = "PART_SelectedRange";

    /// <summary>The default upper range boundary.</summary>
    private const double DefaultMaximum = 10;

    /// <summary>The midpoint multiplier.</summary>
    private const double Half = 0.5;

    /// <summary>The element of the template that shows the selection range.</summary>
    private FrameworkElement? _selectionRangeElement;

    /// <summary>The element of the template that shows the range up to the value.</summary>
    private FrameworkElement? _selectedRangeElement;

    /// <summary>The track of the template.</summary>
    private Track? _track;

    /// <summary>The tool tip that shows the value while the thumb is dragged.</summary>
    private ToolTip? _autoToolTip;

    /// <summary>The tool tip the thumb had before the drag.</summary>
    private object? _thumbOriginalToolTip;

    /// <summary>Initializes static members of the <see cref="Slider"/> class: the range defaults, the commands, the thumb drag handlers and the theme style key.</summary>
    static Slider()
    {
        RegisterCommands();
        MinimumProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));
        MaximumProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(DefaultMaximum, FrameworkPropertyMetadataOptions.AffectsMeasure));
        ValueProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));
        FocusableProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(true));
        EventManager.RegisterClassHandler(typeof(Slider), Thumb.DragStartedEvent, new DragStartedEventHandler(OnThumbDragStarted));
        EventManager.RegisterClassHandler(typeof(Slider), Thumb.DragDeltaEvent, new DragDeltaEventHandler(OnThumbDragDelta));
        EventManager.RegisterClassHandler(typeof(Slider), Thumb.DragCompletedEvent, new DragCompletedEventHandler(OnThumbDragCompleted));
        EventManager.RegisterClassHandler(typeof(Slider), Mouse.MouseDownEvent, new MouseButtonEventHandler(OnMouseButtonDown), true);
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(typeof(Slider)));
    }

    /// <summary>Gets or sets the slider axis.</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty)!; set => SetValue(OrientationProperty, value); }

    /// <summary>Gets or sets whether the increasing direction is reversed.</summary>
    public bool IsDirectionReversed { get => (bool)GetValue(IsDirectionReversedProperty)!; set => SetValue(IsDirectionReversedProperty, value); }

    /// <summary>Gets or sets whether a click on the track moves the thumb directly to the pointer.</summary>
    public bool IsMoveToPointEnabled { get => (bool)GetValue(IsMoveToPointEnabledProperty)!; set => SetValue(IsMoveToPointEnabledProperty, value); }

    /// <summary>Gets or sets the track of the template.</summary>
    internal Track? Track { get => _track; set => _track = value; }

    /// <summary>Gets or sets the element of the template that shows the selection range.</summary>
    internal FrameworkElement? SelectionRangeElement { get => _selectionRangeElement; set => _selectionRangeElement = value; }

    /// <summary>Gets or sets the element of the template that shows the range up to the value.</summary>
    internal FrameworkElement? SelectedRangeElement { get => _selectedRangeElement; set => _selectedRangeElement = value; }

    /// <summary>Finds the track and the range elements of the template.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        SelectionRangeElement = GetTemplateChild(SelectionRangeElementName) as FrameworkElement;
        SelectedRangeElement = GetTemplateChild(SelectedRangeElementName) as FrameworkElement;
        Track = GetTemplateChild(TrackName) as Track;
        _autoToolTip?.PlacementTarget = Track?.Thumb;
        BindTickBars(this);
    }

    /// <summary>Creates the automation peer for this slider.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.SliderAutomationPeer(this);

    /// <summary>Moves the value to the point of the track that a click reached, when the slider moves to the point.</summary>
    /// <param name="e">The mouse button event.</param>
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (IsMoveToPointEnabled && Track is { Thumb: { } thumb } track && !thumb.IsMouseOver)
        {
            var newValue = track.ValueFromPoint(e.GetPosition(track));
            if (double.IsFinite(newValue))
            {
                UpdateValue(newValue);
            }

            e.Handled = true;
        }

        base.OnPreviewMouseLeftButtonDown(e);
    }

    /// <summary>Changes the value using directional keys and range endpoints, through the commands of the slider.</summary>
    /// <param name="e">The key event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        e.Handled = ExecuteKey(e.Key);
    }

    /// <summary>Sizes the selection range elements again after the slider is arranged.</summary>
    /// <param name="arrangeBounds">The final size.</param>
    /// <returns>The size the slider used.</returns>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        var size = base.ArrangeOverride(arrangeBounds);
        UpdateSelectionRangeElementPositionAndSize();
        UpdateSelectedRangeElementSize();
        return size;
    }

    /// <summary>Sizes the selection range elements again after the value changes.</summary>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The current value.</param>
    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        UpdateSelectionRangeElementPositionAndSize();
        UpdateSelectedRangeElementSize();
    }

    /// <summary>Coerces the selection again after the lower boundary changes.</summary>
    /// <param name="oldMinimum">The previous boundary.</param>
    /// <param name="newMinimum">The current boundary.</param>
    protected override void OnMinimumChanged(double oldMinimum, double newMinimum) => CoerceValue(SelectionStartProperty);

    /// <summary>Coerces the selection again after the upper boundary changes.</summary>
    /// <param name="oldMaximum">The previous boundary.</param>
    /// <param name="newMaximum">The current boundary.</param>
    protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
    {
        CoerceValue(SelectionStartProperty);
        CoerceValue(SelectionEndProperty);
    }

    /// <summary>Shows the automatic tool tip, if the slider has one, and takes the thumb it belongs to.</summary>
    /// <param name="e">The drag event data.</param>
    protected virtual void OnThumbDragStarted(DragStartedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.OriginalSource is not Thumb thumb || AutoToolTipPlacement == AutoToolTipPlacement.None)
        {
            return;
        }

        _thumbOriginalToolTip = thumb.ToolTip;
        _autoToolTip ??= new ToolTip
        {
            Placement = PlacementMode.Custom,
            PlacementTarget = thumb,
            CustomPopupPlacementCallback = AutoToolTipCustomPlacementCallback,
        };
        thumb.ToolTip = _autoToolTip;
        _autoToolTip.Content = GetAutoToolTipNumber();
        _autoToolTip.IsOpen = true;
        (_autoToolTip.Parent as Popup)?.Reposition();
    }

    /// <summary>Moves the value by the distance the thumb of the track was dragged, and updates the automatic tool tip.</summary>
    /// <param name="e">The drag event data.</param>
    protected virtual void OnThumbDragDelta(DragDeltaEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Track is not { } track || !ReferenceEquals(e.OriginalSource, track.Thumb))
        {
            return;
        }

        var newValue = Value + track.ValueFromDistance(e.HorizontalChange, e.VerticalChange);
        if (double.IsFinite(newValue))
        {
            UpdateValue(newValue);
        }

        if (AutoToolTipPlacement == AutoToolTipPlacement.None)
        {
            return;
        }

        _autoToolTip ??= new ToolTip();
        _autoToolTip.Content = GetAutoToolTipNumber();
        track.Thumb.ToolTip = _autoToolTip;
        _autoToolTip.IsOpen = true;
        (_autoToolTip.Parent as Popup)?.Reposition();
    }

    /// <summary>Closes the automatic tool tip and gives the thumb its own tool tip back.</summary>
    /// <param name="e">The drag event data.</param>
    protected virtual void OnThumbDragCompleted(DragCompletedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.OriginalSource is not Thumb thumb || AutoToolTipPlacement == AutoToolTipPlacement.None)
        {
            return;
        }

        _autoToolTip?.IsOpen = false;
        thumb.ToolTip = _thumbOriginalToolTip;
    }

    /// <summary>Lets the tick bars of the template take the values of the slider now that its track is known, as WPF does when it applies the template of a tick bar.</summary>
    /// <param name="visual">The visual whose descendants are searched.</param>
    private static void BindTickBars(DependencyObject visual)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(visual); index++)
        {
            var child = VisualTreeHelper.GetChild(visual, index);
            (child as TickBar)?.BindToTemplatedParent();
            BindTickBars(child);
        }
    }

    /// <summary>Gives the focus to the slider when the left button goes down on it.</summary>
    /// <param name="sender">The slider.</param>
    /// <param name="e">The mouse button event.</param>
    private static void OnMouseButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        var slider = (Slider)sender;
        if (slider.IsKeyboardFocusWithin)
        {
            return;
        }

        e.Handled = slider.Focus() || e.Handled;
    }

    /// <summary>Sets the offset of a range element along the side of the canvas that the slider lays it out from.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The canvas offset property.</param>
    /// <param name="offset">The offset.</param>
    private static void SetRangeOffset(FrameworkElement element, DependencyProperty property, double offset) => element.SetValue(property, offset);

    /// <summary>Passes a drag start of a thumb on to the slider.</summary>
    /// <param name="sender">The slider.</param>
    /// <param name="e">The drag event data.</param>
    private static void OnThumbDragStarted(object sender, DragStartedEventArgs e) => ((Slider)sender).OnThumbDragStarted(e);

    /// <summary>Passes a drag step of a thumb on to the slider.</summary>
    /// <param name="sender">The slider.</param>
    /// <param name="e">The drag event data.</param>
    private static void OnThumbDragDelta(object sender, DragDeltaEventArgs e) => ((Slider)sender).OnThumbDragDelta(e);

    /// <summary>Passes the end of the drag of a thumb on to the slider.</summary>
    /// <param name="sender">The slider.</param>
    /// <param name="e">The drag event data.</param>
    private static void OnThumbDragCompleted(object sender, DragCompletedEventArgs e) => ((Slider)sender).OnThumbDragCompleted(e);

    /// <summary>Validates a value that must be a finite number.</summary>
    /// <param name="value">The candidate value.</param>
    /// <returns>Whether the value is neither NaN nor infinite.</returns>
    private static bool IsValidDoubleValue(object? value) => value is double number && double.IsFinite(number);

    /// <summary>Executes the command of a key, reading the directional keys as the orientation and the direction of the slider require.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key is a key of the slider.</returns>
    private bool ExecuteKey(Key key)
    {
        var reversed = IsDirectionReversed;

        // A mirrored horizontal slider is inverted for the left and right keys, as Slider.IsInverted does.
        var horizontalInverted = reversed != (FlowDirection == FlowDirection.RightToLeft);
        return key switch
        {
            Key.Right => MoveSmall(!horizontalInverted),
            Key.Left => MoveSmall(horizontalInverted),
            Key.Up => MoveSmall(!reversed),
            Key.Down => MoveSmall(reversed),
            Key.PageUp => MoveLarge(!reversed),
            Key.PageDown => MoveLarge(reversed),
            Key.Home => Minimize(),
            Key.End => Maximize(),
            _ => false,
        };
    }

    /// <summary>Executes the small change command of a key in the direction the slider reads it.</summary>
    /// <param name="increase">Whether the key increases the value.</param>
    /// <returns>True, as the key is handled.</returns>
    private bool MoveSmall(bool increase)
    {
        if (increase)
        {
            OnIncreaseSmall();
        }
        else
        {
            OnDecreaseSmall();
        }

        return true;
    }

    /// <summary>Executes the minimize command of the Home key.</summary>
    /// <returns>True, as the key is handled.</returns>
    private bool Minimize()
    {
        OnMinimizeValue();
        return true;
    }

    /// <summary>Executes the maximize command of the End key.</summary>
    /// <returns>True, as the key is handled.</returns>
    private bool Maximize()
    {
        OnMaximizeValue();
        return true;
    }

    /// <summary>Executes the large change command of a key in the direction the slider reads it.</summary>
    /// <param name="increase">Whether the key increases the value.</param>
    /// <returns>True, as the key is handled.</returns>
    private bool MoveLarge(bool increase)
    {
        if (increase)
        {
            OnIncreaseLarge();
        }
        else
        {
            OnDecreaseLarge();
        }

        return true;
    }

    /// <summary>Formats the value for the automatic tool tip with the precision of the slider.</summary>
    /// <returns>The text.</returns>
    private string GetAutoToolTipNumber()
    {
        var format = (NumberFormatInfo)NumberFormatInfo.CurrentInfo.Clone();
        format.NumberDecimalDigits = AutoToolTipPrecision;
        return Value.ToString("N", format);
    }

    /// <summary>Places the automatic tool tip beside the thumb on the side that <see cref="AutoToolTipPlacement"/> names.</summary>
    /// <param name="popupSize">The size of the tool tip.</param>
    /// <param name="targetSize">The size of the thumb.</param>
    /// <param name="offset">The offset of the placement.</param>
    /// <returns>The placement.</returns>
    private CustomPopupPlacement[] AutoToolTipCustomPlacementCallback(Size popupSize, Size targetSize, Point offset)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var centered = horizontal ? (targetSize.Width - popupSize.Width) * Half : (targetSize.Height - popupSize.Height) * Half;
        var axis = horizontal ? PopupPrimaryAxis.Horizontal : PopupPrimaryAxis.Vertical;
        return AutoToolTipPlacement switch
        {
            AutoToolTipPlacement.TopLeft => [new(horizontal ? new Point(centered, -popupSize.Height) : new Point(-popupSize.Width, centered), axis)],
            AutoToolTipPlacement.BottomRight => [new(horizontal ? new Point(centered, targetSize.Height) : new Point(targetSize.Width, centered), axis)],
            _ => [],
        };
    }

    /// <summary>Positions and sizes the selection range element of the template along the track.</summary>
    private void UpdateSelectionRangeElementPositionAndSize()
    {
        if (Track is not { } track || SelectionEnd < SelectionStart || SelectionRangeElement is not { } rangeElement)
        {
            return;
        }

        var thumbSize = track.Thumb?.RenderSize ?? default;
        var horizontal = Orientation == Orientation.Horizontal;
        var valueToSize = GetValueToSize(track.RenderSize, thumbSize, horizontal);
        var thumbHalf = (horizontal ? thumbSize.Width : thumbSize.Height) * Half;
        var length = (SelectionEnd - SelectionStart) * valueToSize;
        if (horizontal)
        {
            rangeElement.Width = length;
            Canvas.SetLeft(rangeElement, thumbHalf + (Math.Max(IsDirectionReversed ? Maximum - SelectionEnd : SelectionStart - Minimum, 0) * valueToSize));
            return;
        }

        rangeElement.Height = length;
        Canvas.SetTop(rangeElement, thumbHalf + (Math.Max(IsDirectionReversed ? SelectionStart - Minimum : Maximum - SelectionEnd, 0) * valueToSize));
    }

    /// <summary>Sizes the element of the template that shows the range up to the value.</summary>
    private void UpdateSelectedRangeElementSize()
    {
        if (Track is not { } track || SelectedRangeElement is not { } rangeElement)
        {
            return;
        }

        var thumbSize = track.Thumb?.RenderSize ?? default;
        var horizontal = Orientation == Orientation.Horizontal;
        var length = (Value - Minimum) * GetValueToSize(track.RenderSize, thumbSize, horizontal);
        var thumbHalf = (horizontal ? thumbSize.Width : thumbSize.Height) * Half;
        if (horizontal)
        {
            rangeElement.Width = length;
            SetRangeOffset(rangeElement, IsDirectionReversed ? Canvas.RightProperty : Canvas.LeftProperty, thumbHalf);
            return;
        }

        rangeElement.Height = length;
        SetRangeOffset(rangeElement, IsDirectionReversed ? Canvas.TopProperty : Canvas.BottomProperty, thumbHalf);
    }

    /// <summary>Gets the length one unit of the range has along the track, which the thumb does not cover.</summary>
    /// <param name="trackSize">The size of the track.</param>
    /// <param name="thumbSize">The size of the thumb.</param>
    /// <param name="horizontal">Whether the slider is horizontal.</param>
    /// <returns>The length of one unit, or zero when the range or the room is empty.</returns>
    private double GetValueToSize(Size trackSize, Size thumbSize, bool horizontal)
    {
        var range = Maximum - Minimum;
        var track = horizontal ? trackSize.Width : trackSize.Height;
        var thumb = horizontal ? thumbSize.Width : thumbSize.Height;
        return LayoutTransformMath.AreClose(range, 0) || LayoutTransformMath.AreClose(track, thumb) ? 0 : Math.Max(0.0, (track - thumb) / range);
    }

    /// <summary>Moves the value to the nearest tick, within the range.</summary>
    /// <param name="value">The requested value.</param>
    private void UpdateValue(double value)
    {
        var snapped = SnapToTick(value);
        if (LayoutTransformMath.AreClose(snapped, Value))
        {
            return;
        }

        SetCurrentValue(ValueProperty, Math.Max(Minimum, Math.Min(Maximum, snapped)));
    }
}
