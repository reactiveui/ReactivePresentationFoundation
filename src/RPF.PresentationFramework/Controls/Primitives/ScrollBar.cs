// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/ScrollBar.cs.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <summary>
/// Scrolls a range with line buttons, a track with page buttons and a thumb. On its own it moves its value and raises the scroll event; in
/// the template of a scroll viewer it sends the scroll commands to the viewer instead.
/// </summary>
[TemplatePart(Name = TrackName, Type = typeof(Track))]
public partial class ScrollBar : RangeBase
{
    /// <summary>Identifies the Scroll routed event.</summary>
    public static readonly RoutedEvent ScrollEvent = EventManager.RegisterRoutedEvent(
        nameof(Scroll),
        RoutingStrategy.Bubble,
        typeof(ScrollEventHandler),
        typeof(ScrollBar));

    /// <summary>Identifies the Orientation dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(ScrollBar),
        new FrameworkPropertyMetadata(Orientation.Vertical),
        IsValidOrientation);

    /// <summary>Identifies the ViewportSize dependency property.</summary>
    public static readonly DependencyProperty ViewportSizeProperty = DependencyProperty.Register(
        nameof(ViewportSize),
        typeof(double),
        typeof(ScrollBar),
        new FrameworkPropertyMetadata(0D),
        static value => value is double size && ScrollDoubleUtil.IsFinite(size) && size >= 0);

    /// <summary>The name of the track part of the template.</summary>
    private const string TrackName = "PART_Track";

    /// <summary>The distance across the scroll bar beyond which a dragged thumb returns to where its drag started.</summary>
    private const double MaxPerpendicularDelta = 150;

    /// <summary>Half of a length, which places a point at the center of the thumb.</summary>
    private const double Half = 0.5;

    /// <summary>The point that tells that no right button release over the track was recorded.</summary>
    private static readonly Point NoClickPoint = new(-1, -1);

    /// <summary>The track of the template.</summary>
    private Track? _track;

    /// <summary>The last point of a right button release over the track, in its coordinates, for the scroll here command.</summary>
    private Point _latestRightButtonClickPoint = NoClickPoint;

    /// <summary>Whether the maximum is greater than the minimum, which the scroll bar needs to be enabled.</summary>
    private bool _canScroll = true;

    /// <summary>Whether the thumb has moved the value since its drag started.</summary>
    private bool _hasScrolled;

    /// <summary>Whether the scroll bar moves its own value, rather than sending the scroll commands to its templated parent.</summary>
    private bool _isStandalone = true;

    /// <summary>Whether the context menu of the scroll bar is opening, while its default context menu is given.</summary>
    private bool _openingContextMenu;

    /// <summary>The value when the thumb drag started.</summary>
    private double _previousValue;

    /// <summary>The distance of a shift-press from the center of the thumb, which the first drag movement makes up.</summary>
    private Vector _thumbOffset;

    /// <summary>The distance the thumb was dragged since its drag started, which tells how far the pointer left the scroll bar.</summary>
    private Vector _dragDistance;

    /// <summary>Initializes static members of the <see cref="ScrollBar"/> class: its theme style key, focus default, thumb handlers and commands.</summary>
    static ScrollBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ScrollBar), new FrameworkPropertyMetadata(typeof(ScrollBar)));
        FocusableProperty.OverrideMetadata(typeof(ScrollBar), new FrameworkPropertyMetadata(false));
        EventManager.RegisterClassHandler(typeof(ScrollBar), Thumb.DragStartedEvent, new DragStartedEventHandler(OnThumbDragStarted));
        EventManager.RegisterClassHandler(typeof(ScrollBar), Thumb.DragDeltaEvent, new DragDeltaEventHandler(OnThumbDragDelta));
        EventManager.RegisterClassHandler(typeof(ScrollBar), Thumb.DragCompletedEvent, new DragCompletedEventHandler(OnThumbDragCompleted));
        ContextMenuProperty.OverrideMetadata(typeof(ScrollBar), new FrameworkPropertyMetadata(null, null, CoerceContextMenu));
        RegisterCommands();
    }

    /// <summary>Occurs when the scroll bar moves its value, or asks its templated parent to scroll.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 declares Scroll with the ScrollEventHandler delegate, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 declares Scroll with the ScrollEventHandler delegate, so the public contract keeps it.")]
    public event ScrollEventHandler Scroll
    {
        add => AddHandler(ScrollEvent, value);
        remove => RemoveHandler(ScrollEvent, value);
    }

    /// <summary>Gets or sets the orientation of the scroll bar.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty)!;
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets the size of the visible part of the content, in the units of the range.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double ViewportSize
    {
        get => (double)GetValue(ViewportSizeProperty)!;
        set => SetValue(ViewportSizeProperty, value);
    }

    /// <summary>Gets the track of the template.</summary>
    public Track? Track => _track;

    /// <summary>Gets or sets a value indicating whether the scroll bar moves its own value; one in the template of a scroll viewer does not.</summary>
    internal bool IsStandalone
    {
        get => _isStandalone;
        set => _isStandalone = value;
    }

    /// <summary>Gets a value indicating whether the scroll bar is enabled: also not while its maximum is not greater than its minimum.</summary>
    protected override bool IsEnabledCore => base.IsEnabledCore && _canScroll;

    /// <summary>Gets the element the scroll commands of a scroll bar in a template go to: the templated parent, or the scroll bar itself.</summary>
    private IInputElement CommandTarget => TemplatedParent as IInputElement ?? this;

    /// <summary>Takes the track from the template.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _track = GetTemplateChild(TrackName) as Track;
    }

    /// <summary>Tells whether a value is a valid orientation.</summary>
    /// <param name="o">The value.</param>
    /// <returns>Whether the value is horizontal or vertical.</returns>
    internal static bool IsValidOrientation(object? o) => o is Orientation.Horizontal or Orientation.Vertical;

    /// <summary>Raises the scroll event with the current value.</summary>
    /// <param name="scrollEventType">The kind of scroll.</param>
    internal void RaiseScrollEvent(ScrollEventType scrollEventType) => RaiseEvent(new ScrollEventArgs(scrollEventType, Value) { Source = this });

    /// <summary>Creates the automation peer of the scroll bar.</summary>
    /// <returns>The scroll bar automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new ScrollBarAutomationPeer(this);

    /// <summary>A shift-press on the track moves the value to the point, as if the thumb had been dragged there.</summary>
    /// <param name="e">The mouse event.</param>
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _thumbOffset = default;
        if (Track is { IsMouseOver: true } track && (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
        {
            var newValue = track.ValueFromPoint(e.GetPosition(track));
            if (ScrollDoubleUtil.IsFinite(newValue))
            {
                ChangeValue(newValue, false);
            }

            if (track.Thumb is { IsMouseOver: true } thumb)
            {
                // The thumb jumps to the point, centered on it, so the drag that follows makes up the distance from the center.
                var thumbPoint = e.GetPosition(thumb);
                _thumbOffset = thumbPoint - new Point(thumb.ActualWidth * Half, thumb.ActualHeight * Half);
            }
            else
            {
                e.Handled = true;
            }
        }

        base.OnPreviewMouseLeftButtonDown(e);
    }

    /// <summary>Records where on the track the right button was released, for the scroll here command of the context menu.</summary>
    /// <param name="e">The mouse event.</param>
    protected override void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _latestRightButtonClickPoint = Track is { } track ? e.GetPosition(track) : NoClickPoint;
        base.OnPreviewMouseRightButtonUp(e);
    }

    /// <summary>Gives the scroll bar its default context menu while it opens, unless it has one of its own.</summary>
    /// <param name="e">The context menu event.</param>
    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);
        if (e.Handled)
        {
            return;
        }

        _openingContextMenu = true;
        CoerceValue(ContextMenuProperty);
    }

    /// <summary>Takes the default context menu away again when it closes.</summary>
    /// <param name="e">The context menu event.</param>
    protected override void OnContextMenuClosing(ContextMenuEventArgs e)
    {
        base.OnContextMenuClosing(e);
        _openingContextMenu = false;
        CoerceValue(ContextMenuProperty);
    }

    /// <summary>Updates whether the scroll bar can scroll when its range changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != MaximumProperty && e.Property != MinimumProperty)
        {
            return;
        }

        var canScrollNew = Maximum > Minimum;
        if (canScrollNew == _canScroll)
        {
            return;
        }

        _canScroll = canScrollNew;
        CoerceValue(IsEnabledProperty);
    }

    /// <summary>Remembers the value when a thumb drag starts.</summary>
    /// <param name="sender">The scroll bar.</param>
    /// <param name="e">The event data.</param>
    private static void OnThumbDragStarted(object sender, DragStartedEventArgs e)
    {
        if (sender is not ScrollBar scrollBar)
        {
            return;
        }

        scrollBar._hasScrolled = false;
        scrollBar._previousValue = scrollBar.Value;
        scrollBar._dragDistance = default;
    }

    /// <summary>Moves the value by the distance the thumb was dragged.</summary>
    /// <param name="sender">The scroll bar.</param>
    /// <param name="e">The event data.</param>
    private static void OnThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (sender is not ScrollBar scrollBar)
        {
            return;
        }

        // A thumb reports each movement on its own; the offset of a shift-press is made up by the first movement only.
        var offset = scrollBar._thumbOffset;
        scrollBar._thumbOffset = default;
        scrollBar._dragDistance += new Vector(e.HorizontalChange, e.VerticalChange);
        scrollBar.UpdateValue(e.HorizontalChange + offset.X, e.VerticalChange + offset.Y);
    }

    /// <summary>Finishes a thumb drag that moved the value.</summary>
    /// <param name="sender">The scroll bar.</param>
    /// <param name="e">The event data.</param>
    private static void OnThumbDragCompleted(object sender, DragCompletedEventArgs e) => ((ScrollBar)sender).OnThumbDragCompleted();

    /// <summary>
    /// Gives a scroll bar its default context menu while that menu opens, when no context menu was set: vertical, or horizontal in the
    /// flow direction.
    /// </summary>
    /// <param name="o">The scroll bar.</param>
    /// <param name="value">The context menu.</param>
    /// <returns>The context menu to use.</returns>
    private static object? CoerceContextMenu(DependencyObject o, object? value)
    {
        var scrollBar = (ScrollBar)o;
        if (!scrollBar._openingContextMenu || !HasDefaultContextMenu(scrollBar))
        {
            return value;
        }

        if (scrollBar.Orientation == Orientation.Vertical)
        {
            return CreateVerticalContextMenu();
        }

        return scrollBar.FlowDirection == FlowDirection.LeftToRight ? CreateHorizontalContextMenu(false) : CreateHorizontalContextMenu(true);
    }

    /// <summary>Tells whether a scroll bar has no context menu but the default value, which no expression, animation or coercion changes.</summary>
    /// <param name="scrollBar">The scroll bar.</param>
    /// <returns>Whether the scroll bar gets the default context menu.</returns>
    private static bool HasDefaultContextMenu(ScrollBar scrollBar)
    {
        var source = DependencyPropertyHelper.GetValueSource(scrollBar, ContextMenuProperty);
        return source.BaseValueSource == BaseValueSource.Default && !source.IsExpression && !source.IsAnimated && !source.IsCoerced;
    }

    /// <summary>Moves the value by the change a drag distance makes, or back to the start value when the pointer left the scroll bar far.</summary>
    /// <param name="horizontalDragDelta">The horizontal distance.</param>
    /// <param name="verticalDragDelta">The vertical distance.</param>
    private void UpdateValue(double horizontalDragDelta, double verticalDragDelta)
    {
        if (Track is not { } track)
        {
            return;
        }

        var valueDelta = track.ValueFromDistance(horizontalDragDelta, verticalDragDelta);
        if (!ScrollDoubleUtil.IsFinite(valueDelta) || ScrollDoubleUtil.IsZero(valueDelta))
        {
            return;
        }

        var currentValue = Value;
        var newValue = currentValue + valueDelta;
        var perpendicularDragDelta = Orientation == Orientation.Horizontal ? Math.Abs(_dragDistance.Y) : Math.Abs(_dragDistance.X);
        if (ScrollDoubleUtil.GreaterThan(perpendicularDragDelta, MaxPerpendicularDelta))
        {
            newValue = _previousValue;
        }

        if (ScrollDoubleUtil.AreClose(currentValue, newValue))
        {
            return;
        }

        _hasScrolled = true;
        ChangeValue(newValue, true);
        RaiseScrollEvent(ScrollEventType.ThumbTrack);
    }

    /// <summary>Commits a deferred scroll and raises the end of the scroll, when the thumb moved the value.</summary>
    private void OnThumbDragCompleted()
    {
        if (!_hasScrolled)
        {
            return;
        }

        FinishDrag();
        RaiseScrollEvent(ScrollEventType.EndScroll);
    }

    /// <summary>Scrolls the templated parent to the value of a deferred thumb drag, when it defers scrolling.</summary>
    private void FinishDrag()
    {
        var value = Value;
        var command = Orientation == Orientation.Horizontal ? DeferScrollToHorizontalOffsetCommand : DeferScrollToVerticalOffsetCommand;
        if (!command.CanExecute(value, CommandTarget))
        {
            return;
        }

        ChangeValue(value, false);
    }

    /// <summary>
    /// Moves to a value within the range: a standalone scroll bar sets its value, and one in a template asks its templated parent to
    /// scroll there, deferred while a thumb is dragged when the parent defers scrolling.
    /// </summary>
    /// <param name="newValue">The value.</param>
    /// <param name="defer">Whether the move is part of a thumb drag.</param>
    private void ChangeValue(double newValue, bool defer)
    {
        newValue = Math.Min(Math.Max(newValue, Minimum), Maximum);
        if (IsStandalone)
        {
            Value = newValue;
            return;
        }

        var target = CommandTarget;
        var horizontal = Orientation == Orientation.Horizontal;
        if (defer)
        {
            var deferred = horizontal ? DeferScrollToHorizontalOffsetCommand : DeferScrollToVerticalOffsetCommand;
            if (deferred.CanExecute(newValue, target))
            {
                deferred.Execute(newValue, target);
                return;
            }
        }

        var command = horizontal ? ScrollToHorizontalOffsetCommand : ScrollToVerticalOffsetCommand;
        if (!command.CanExecute(newValue, target))
        {
            return;
        }

        command.Execute(newValue, target);
    }

    /// <summary>Moves to the value at the last right button release over the track, for the scroll here command.</summary>
    private void ScrollToLastMousePoint()
    {
        if (Track is not { } track || _latestRightButtonClickPoint == NoClickPoint)
        {
            return;
        }

        var newValue = track.ValueFromPoint(_latestRightButtonClickPoint);
        if (!ScrollDoubleUtil.IsFinite(newValue))
        {
            return;
        }

        ChangeValue(newValue, false);
        _latestRightButtonClickPoint = NoClickPoint;
        RaiseScrollEvent(ScrollEventType.ThumbPosition);
    }
}
