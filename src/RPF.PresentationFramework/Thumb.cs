// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;

namespace System.Windows.Controls.Primitives;

/// <summary>Reports a pointer gesture as routed drag notifications.</summary>
public class Thumb : Control
{
    /// <summary>Identifies the read-only dragging state.</summary>
    public static readonly DependencyProperty IsDraggingProperty;

    /// <summary>Identifies the beginning of a drag.</summary>
    public static readonly RoutedEvent DragStartedEvent = EventManager.RegisterRoutedEvent(
        nameof(DragStarted),
        RoutingStrategy.Bubble,
        typeof(DragStartedEventHandler),
        typeof(Thumb));

    /// <summary>Identifies an incremental drag movement.</summary>
    public static readonly RoutedEvent DragDeltaEvent = EventManager.RegisterRoutedEvent(
        nameof(DragDelta),
        RoutingStrategy.Bubble,
        typeof(DragDeltaEventHandler),
        typeof(Thumb));

    /// <summary>Identifies completion or cancellation of a drag.</summary>
    public static readonly RoutedEvent DragCompletedEvent = EventManager.RegisterRoutedEvent(
        nameof(DragCompleted),
        RoutingStrategy.Bubble,
        typeof(DragCompletedEventHandler),
        typeof(Thumb));

    /// <summary>Authorizes updates to the dragging state.</summary>
    private static readonly DependencyPropertyKey IsDraggingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsDragging),
        typeof(bool),
        typeof(Thumb),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, static (owner, args) => ((Thumb)owner).OnDraggingChanged(args)));

    /// <summary>Stores the visual-root position at the beginning of the drag.</summary>
    private Point _origin;

    /// <summary>Stores the last delivered visual-root pointer position.</summary>
    private Point _last;

    /// <summary>Serializes state and event callbacks while starting a gesture.</summary>
    private bool _startingDrag;

    /// <summary>Prevents completion callbacks from replacing a partially completed gesture.</summary>
    private bool _completingDrag;

    /// <summary>Initializes the default focus behavior for drag handles.</summary>
    static Thumb()
    {
        IsDraggingProperty = IsDraggingPropertyKey.DependencyProperty;
        FocusableProperty.OverrideMetadata(typeof(Thumb), new FrameworkPropertyMetadata(false));
    }

    /// <summary>Occurs when a pointer gesture begins.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF public drag event delegate type.")]
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF public drag event delegate type.")]
    public event DragStartedEventHandler DragStarted { add => AddHandler(DragStartedEvent, value); remove => RemoveHandler(DragStartedEvent, value); }

    /// <summary>Occurs when the captured pointer moves.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF public drag event delegate type.")]
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF public drag event delegate type.")]
    public event DragDeltaEventHandler DragDelta { add => AddHandler(DragDeltaEvent, value); remove => RemoveHandler(DragDeltaEvent, value); }

    /// <summary>Occurs when the gesture completes or is canceled.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF public drag event delegate type.")]
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF public drag event delegate type.")]
    public event DragCompletedEventHandler DragCompleted { add => AddHandler(DragCompletedEvent, value); remove => RemoveHandler(DragCompletedEvent, value); }

    /// <summary>Gets whether a pointer drag is active.</summary>
    public bool IsDragging { get => (bool)GetValue(IsDraggingProperty)!; protected set => SetValue(IsDraggingPropertyKey, value); }

    /// <summary>Cancels the active drag and reports canceled completion.</summary>
    public void CancelDrag()
    {
        VerifyAccess();
        CompleteDrag(true);
    }

    /// <summary>Responds to a change in dragging state.</summary>
    /// <param name="e">The property change.</param>
    protected virtual void OnDraggingChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ThumbAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null || Background is not { } background)
        {
            return;
        }

        drawingContext.DrawRectangle(background, null, new(0, 0, RenderSize.Width, RenderSize.Height));
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(Point position)
    {
        base.OnPointerPressed(position);
        if (_startingDrag || _completingDrag)
        {
            return;
        }

        _startingDrag = true;
        try
        {
            CancelDrag();
            if (!CanDrag() || !double.IsFinite(position.X) || !double.IsFinite(position.Y))
            {
                return;
            }

            _origin = RootPosition(position);
            _last = _origin;
            if (!double.IsFinite(_origin.X) || !double.IsFinite(_origin.Y))
            {
                return;
            }

            SetValue(IsDraggingPropertyKey, true);
            if (IsDragging)
            {
                RaiseEvent(new DragStartedEventArgs(position.X, position.Y));
            }
        }
        catch (Exception exception)
        {
            CancelAfterFailure(exception);
        }
        finally
        {
            _startingDrag = false;
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(Point position)
    {
        base.OnPointerMoved(position);
        if (!IsDragging || !double.IsFinite(position.X) || !double.IsFinite(position.Y))
        {
            return;
        }

        var current = RootPosition(position);
        var horizontal = current.X - _last.X;
        var vertical = current.Y - _last.Y;
        if (!double.IsFinite(horizontal) || !double.IsFinite(vertical))
        {
            CancelDrag();
            return;
        }

        _last = current;
        if (horizontal == 0 && vertical == 0)
        {
            return;
        }

        try
        {
            RaiseEvent(new DragDeltaEventArgs(horizontal, vertical));
        }
        catch (Exception exception)
        {
            CancelAfterFailure(exception);
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        if (IsDragging && double.IsFinite(position.X) && double.IsFinite(position.Y))
        {
            var current = RootPosition(position);
            if (double.IsFinite(current.X - _origin.X) && double.IsFinite(current.Y - _origin.Y))
            {
                _last = current;
            }
        }

        CompleteDrag(!IsEnabled || Visibility != Visibility.Visible);
    }

    /// <inheritdoc/>
    protected override void OnPointerCanceled()
    {
        base.OnPointerCanceled();
        CancelDrag();
    }

    /// <inheritdoc/>
    protected override void OnVisualParentChanged()
    {
        base.OnVisualParentChanged();
        CancelDrag();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if ((e.Property != IsEnabledProperty || IsEnabled) && (e.Property != VisibilityProperty || Visibility == Visibility.Visible))
        {
            return;
        }

        CancelDrag();
    }

    /// <summary>Ends the gesture exactly once before notifying routed handlers.</summary>
    /// <param name="canceled">Whether the gesture was canceled.</param>
    private void CompleteDrag(bool canceled)
    {
        if (_completingDrag || !IsDragging)
        {
            return;
        }

        var horizontal = _last.X - _origin.X;
        var vertical = _last.Y - _origin.Y;
        ExceptionDispatchInfo? failure = null;
        _completingDrag = true;
        try
        {
            try
            {
                SetValue(IsDraggingPropertyKey, false);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }

            try
            {
                RaiseEvent(new DragCompletedEventArgs(horizontal, vertical, canceled));
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }
        finally
        {
            _completingDrag = false;
        }

        failure?.Throw();
    }

    /// <summary>Cancels a failed gesture while preserving its first callback exception.</summary>
    /// <param name="exception">The original gesture failure.</param>
    [DoesNotReturn]
    private void CancelAfterFailure(Exception exception)
    {
        var failure = ExceptionDispatchInfo.Capture(exception);
        try
        {
            CancelDrag();
        }
        catch
        {
            failure.Throw();
        }

        failure.Throw();
    }

    /// <summary>Checks interaction eligibility after synchronous state callbacks.</summary>
    /// <returns>Whether this visual chain permits a drag.</returns>
    private bool CanDrag()
    {
        for (Visual? visual = this; visual is not null; visual = visual.VisualParent)
        {
            if (visual is UIElement { IsEnabled: false } or UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Normalizes local input across layout movement of this thumb.</summary>
    /// <param name="position">The current local position.</param>
    /// <returns>The stable visual-root position.</returns>
    private Point RootPosition(Point position)
    {
        for (var visual = (Visual)this; visual.VisualParent is not null; visual = visual.VisualParent)
        {
            position = new(position.X + visual.Bounds.X, position.Y + visual.Bounds.Y);
        }

        return position;
    }
}
