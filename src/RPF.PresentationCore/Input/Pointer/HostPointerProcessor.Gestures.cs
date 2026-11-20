// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Input;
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
        contact.BarrelAtDown = (report.PenState & HostPenState.Barrel) != 0;
    }

    /// <summary>Forgets the gesture state of a contact.</summary>
    /// <param name="contact">The contact.</param>
    private static void ResetGesture(PointerContact contact)
    {
        contact.Dragged = false;
        contact.Held = false;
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
    private static void MoveGesture(PointerContact contact, in HostPointerReport report)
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

        if (contact.Held)
        {
            contact.Held = false;
            RaiseGesture(contact, SystemGesture.HoldLeave, report.Timestamp);
        }

        contact.Dragged = true;
        RaiseGesture(contact, contact.BarrelAtDown ? SystemGesture.RightDrag : SystemGesture.Drag, report.Timestamp);
    }

    /// <summary>Raises the tap gesture for a press that ended quickly and without moving, and the end of a hold.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report of the release.</param>
    private static void EndGesture(PointerContact contact, in HostPointerReport report)
    {
        if (contact.Held)
        {
            contact.Held = false;
            RaiseGesture(contact, SystemGesture.HoldLeave, report.Timestamp);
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
    private static void DetectHold(PointerContact contact, int timestamp)
    {
        if (!contact.Stylus.IsDown || contact.Dragged || contact.Held || unchecked(timestamp - contact.DownTime) < HoldTime)
        {
            return;
        }

        contact.Held = true;
        RaiseGesture(contact, SystemGesture.HoldEnter, timestamp);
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
