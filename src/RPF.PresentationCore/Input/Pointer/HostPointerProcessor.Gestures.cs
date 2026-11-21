// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace RPF.Presentation.Input;

/// <summary>The system gestures that pen and touch contacts produce: tap, drag and hold.</summary>
public sealed partial class HostPointerProcessor
{
    /// <summary>The longest press in milliseconds that still ends as a tap.</summary>
    private const int TapMaximumTime = 500;

    /// <summary>The time in milliseconds a contact has to stay down and still to become a hold.</summary>
    private const int HoldTime = 800;

    /// <summary>The distance in device independent pixels a pen has to move after it went down to become a drag.</summary>
    private const double PenDragDistance = 4;

    /// <summary>The distance in device independent pixels a finger has to move after it went down to become a drag.</summary>
    private const double TouchDragDistance = 10;

    /// <summary>Records the start of the gesture detection for a contact that went down.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report of the press.</param>
    private static void BeginGesture(PointerContact contact, in HostPointerReport report)
    {
        contact.DownTime = report.Timestamp;
        contact.DownPosition = report.Position;
        contact.Dragged = false;
        contact.Held = false;
        contact.HoldCancelledMouse = false;
        contact.BarrelAtDown = (report.PenState & HostPenState.Barrel) != 0;
    }

    /// <summary>Forgets the gesture state of a contact.</summary>
    /// <param name="contact">The contact.</param>
    private static void ResetGesture(PointerContact contact)
    {
        contact.Dragged = false;
        contact.Held = false;
        contact.HoldCancelledMouse = false;
    }

    /// <summary>Reads whether press and hold is on for the element under a contact; as WPF reads it for the tablet platform, the nearest element that sets it decides.</summary>
    /// <param name="target">The element a stylus is over, or null.</param>
    /// <returns>Whether a held contact becomes a hold and a right click.</returns>
    private static bool IsPressAndHoldEnabled(IInputElement? target)
    {
        for (var current = target as DependencyObject; current is not null; current = current is ContentElement content ? MouseGeometry.ContentHost(content) : VisualTreeHelper.GetParent(current))
        {
            if (current.ReadValueSource(Stylus.IsPressAndHoldEnabledProperty, out _) != BaseValueSourceInternal.Default)
            {
                return Stylus.GetIsPressAndHoldEnabled(current);
            }
        }

        return true;
    }

    /// <summary>Raises a system gesture on the target of a stylus.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="gesture">The gesture.</param>
    /// <param name="timestamp">The time of the gesture.</param>
    private static void RaiseGesture(PointerContact contact, SystemGesture gesture, int timestamp)
    {
        var stylus = contact.Stylus;
        _ = RaisePair(
            stylus,
            new StylusSystemGestureEventArgs(stylus, timestamp, gesture) { RoutedEvent = Stylus.PreviewStylusSystemGestureEvent },
            new StylusSystemGestureEventArgs(stylus, timestamp, gesture) { RoutedEvent = Stylus.StylusSystemGestureEvent });
    }

    /// <summary>Raises the drag gesture when a contact that is down moved far enough.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report of the motion.</param>
    private void MoveGesture(PointerContact contact, in HostPointerReport report)
    {
        if (!contact.Stylus.IsDown || contact.Dragged)
        {
            return;
        }

        var distance = contact.Touch is null ? PenDragDistance : TouchDragDistance;
        var moved = report.Position - contact.DownPosition;
        if (moved.Length < distance)
        {
            return;
        }

        var wasHeld = contact.Held;
        if (wasHeld)
        {
            contact.Held = false;
            RaiseGesture(contact, SystemGesture.HoldLeave, report.Timestamp);
        }

        contact.Dragged = true;
        RaiseGesture(contact, contact.BarrelAtDown || wasHeld ? SystemGesture.RightDrag : SystemGesture.Drag, report.Timestamp);
        _ = PromoteHeldRightButton(contact, contact.DownPosition);
    }

    /// <summary>Raises the tap gesture for a press that ended quickly and without moving, and the end of a hold.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report of the release.</param>
    private void EndGesture(PointerContact contact, in HostPointerReport report)
    {
        if (contact.Held)
        {
            contact.Held = false;
            RaiseGesture(contact, SystemGesture.HoldLeave, report.Timestamp);
            RaiseGesture(contact, SystemGesture.RightTap, report.Timestamp);
            PromoteHeldRightClick(contact, report.Position);
            return;
        }

        if (!contact.Dragged && unchecked(report.Timestamp - contact.DownTime) <= TapMaximumTime)
        {
            RaiseGesture(contact, contact.BarrelAtDown ? SystemGesture.RightTap : SystemGesture.Tap, report.Timestamp);
        }

        contact.Dragged = false;
    }

    /// <summary>Raises the hold gesture for a contact that stayed down and still for long enough.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="timestamp">The current time in milliseconds.</param>
    private void DetectHold(PointerContact contact, int timestamp)
    {
        if (!contact.Stylus.IsDown || contact.Dragged || contact.Held || unchecked(timestamp - contact.DownTime) < HoldTime || !IsPressAndHoldEnabled(contact.Stylus.Target))
        {
            return;
        }

        contact.Held = true;
        RaiseGesture(contact, SystemGesture.HoldEnter, timestamp);
        CancelLeftPress(contact);
    }

    /// <summary>Cancels the left mouse press that was promoted for a contact that became a hold, so the release does not click.</summary>
    /// <param name="contact">The contact.</param>
    private void CancelLeftPress(PointerContact contact)
    {
        if (!contact.MouseDown || contact.PromotedButton != MouseButton.Left)
        {
            return;
        }

        PromoteCancel(contact);
        contact.HoldCancelledMouse = true;
    }

    /// <summary>Promotes the release of a hold to a click of the right mouse button when the hold cancelled the left press.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="position">The position of the release relative to the root element.</param>
    private void PromoteHeldRightClick(PointerContact contact, Point position)
    {
        if (!PromoteHeldRightButton(contact, position))
        {
            return;
        }

        PromoteUp(contact, position);
    }

    /// <summary>Presses the right mouse button for a hold that cancelled the left press.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="position">The position relative to the root element.</param>
    /// <returns>Whether the right button was pressed.</returns>
    private bool PromoteHeldRightButton(PointerContact contact, Point position)
    {
        if (!contact.HoldCancelledMouse)
        {
            return false;
        }

        contact.HoldCancelledMouse = false;
        contact.MouseDown = true;
        contact.PromotedButton = MouseButton.Right;
        Promote(contact, Promotion.Down, position);
        return true;
    }

    /// <summary>Starts the timer that detects holds, which runs while a contact is down.</summary>
    private void StartHoldTimer()
    {
        if (_holdTimer is null)
        {
            _holdTimer = new(DispatcherPriority.Input, _root.Dispatcher) { Interval = TimeSpan.FromMilliseconds(HoldTimerInterval) };
            _holdTimer.Tick += OnHoldTimerTick;
        }

        _holdTimer.Start();
    }

    /// <summary>Checks the contacts for holds.</summary>
    /// <param name="sender">The timer.</param>
    /// <param name="e">The event data.</param>
    private void OnHoldTimerTick(object? sender, EventArgs e)
    {
        var timestamp = Environment.TickCount;
        var anyDown = false;
        foreach (var contact in SnapshotContacts())
        {
            anyDown |= contact.Stylus.IsDown;
            DetectHold(contact, timestamp);
        }

        if (anyDown)
        {
            return;
        }

        _holdTimer?.Stop();
    }
}
