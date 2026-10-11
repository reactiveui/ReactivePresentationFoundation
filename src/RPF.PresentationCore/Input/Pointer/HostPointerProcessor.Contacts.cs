// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;

namespace RPF.Presentation.Input;

/// <summary>The sequences of stylus events that pen and touch contacts produce.</summary>
public sealed partial class HostPointerProcessor
{
    /// <summary>The time in milliseconds within which a second stylus tap counts as a double tap, as the default of WPF.</summary>
    private const int StylusDoubleTapTime = 800;

    /// <summary>The distance within which a second stylus tap counts as a double tap, as the default of WPF.</summary>
    private const double StylusDoubleTapDistance = 15;

    /// <summary>The time in milliseconds within which a second touch tap counts as a double tap, as the default of WPF.</summary>
    private const int TouchDoubleTapTime = 300;

    /// <summary>The distance within which a second touch tap counts as a double tap, as the default of WPF.</summary>
    private const double TouchDoubleTapDistance = 45;

    /// <summary>The time of the previous press, which a double tap compares with.</summary>
    private int _lastTapTime;

    /// <summary>The position of the previous press, which a double tap compares with.</summary>
    private Point _lastTapPosition;

    /// <summary>Whether the barrel button was held at the previous press, which a double tap compares with.</summary>
    private bool _lastTapBarrel;

    /// <summary>Raises the button events for the changes of the barrel button and records the eraser state.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    private static void RaiseButtonChanges(PointerContact contact, in HostPointerReport report)
    {
        var stylus = contact.Stylus;
        _ = stylus.SetButton(StylusPointPropertyIds.SecondaryTipButton, (report.PenState & HostPenState.Inverted) != 0);
        var barrel = (report.PenState & HostPenState.Barrel) != 0;
        var changed = barrel != ((contact.PreviousFlags & HostPenState.Barrel) != 0);
        contact.PreviousFlags = report.PenState;
        if (!changed || stylus.SetButton(StylusPointPropertyIds.BarrelButton, barrel) is not { } button)
        {
            return;
        }

        var timestamp = report.Timestamp;
        var previewEvent = barrel ? Stylus.PreviewStylusButtonDownEvent : Stylus.PreviewStylusButtonUpEvent;
        var mainEvent = barrel ? Stylus.StylusButtonDownEvent : Stylus.StylusButtonUpEvent;
        _ = RaisePair(
            stylus,
            new StylusButtonEventArgs(stylus, timestamp, button) { RoutedEvent = previewEvent },
            new StylusButtonEventArgs(stylus, timestamp, button) { RoutedEvent = mainEvent });
    }

    /// <summary>Processes a report of a pen.</summary>
    /// <param name="report">The report.</param>
    private void ProcessPen(in HostPointerReport report)
    {
        var contact = GetContact(report);
        var action = report.Action;
        if (action == HostPointerAction.ProximityIn)
        {
            EnterRange(contact, report);
        }
        else if (action == HostPointerAction.Move)
        {
            Move(contact, report);
        }
        else if (action == HostPointerAction.Down)
        {
            Down(contact, report);
        }
        else if (action == HostPointerAction.Up)
        {
            Up(contact, report);
        }
        else if (action == HostPointerAction.Cancel)
        {
            CancelContact(contact, report.Timestamp);
        }
        else
        {
            LeaveRange(contact, report);
        }
    }

    /// <summary>Processes a report of a touch contact.</summary>
    /// <param name="report">The report.</param>
    private void ProcessTouch(in HostPointerReport report)
    {
        var contact = GetContact(report);
        var action = report.Action;
        if (action == HostPointerAction.Down)
        {
            Down(contact, report);
        }
        else if (action == HostPointerAction.Move)
        {
            Move(contact, report);
        }
        else if (action == HostPointerAction.Up)
        {
            Up(contact, report);
        }
        else if (action == HostPointerAction.Cancel)
        {
            CancelContact(contact, report.Timestamp);
        }

        if (contact.Stylus.InRange)
        {
            return;
        }

        FinishTouch(contact);
    }

    /// <summary>Brings a pen into range when it reports input without a proximity report, which entering the range of a pen that is in range does nothing for.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    private void EnsureInRange(PointerContact contact, in HostPointerReport report)
    {
        EnterRange(contact, report);
    }

    /// <summary>Brings a pen or touch contact into range and raises the in-range events of a pen.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    private void EnterRange(PointerContact contact, in HostPointerReport report)
    {
        var stylus = contact.Stylus;
        if (stylus.InRange)
        {
            return;
        }

        Apply(contact, report);
        stylus.SetRange(true);
        UpdateOver(contact, report.Timestamp);
        if (contact.Touch is not null)
        {
            return;
        }

        var timestamp = report.Timestamp;
        var handled = RaisePair(stylus, new(stylus, timestamp) { RoutedEvent = Stylus.PreviewStylusInRangeEvent }, new(stylus, timestamp) { RoutedEvent = Stylus.StylusInRangeEvent });
        if (handled)
        {
            return;
        }

        PromoteMove(contact, report.Position);
    }

    /// <summary>Takes a pen out of range and raises the out-of-range events.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    private void LeaveRange(PointerContact contact, in HostPointerReport report)
    {
        var stylus = contact.Stylus;
        if (!stylus.InRange)
        {
            return;
        }

        if (stylus.IsDown)
        {
            Up(contact, report);
        }

        var timestamp = report.Timestamp;
        _ = RaisePair(stylus, new(stylus, timestamp) { RoutedEvent = Stylus.PreviewStylusOutOfRangeEvent }, new(stylus, timestamp) { RoutedEvent = Stylus.StylusOutOfRangeEvent });
        PromoteLeave(contact);
        stylus.ChangeCapture(null, CaptureMode.None, timestamp);
        stylus.ChangeOver(null, timestamp);
        UpdatePlugInEnterLeave(contact, timestamp, null);
        stylus.SetRange(false);
    }

    /// <summary>Processes a press of a pen or touch contact.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    private void Down(PointerContact contact, in HostPointerReport report)
    {
        var stylus = contact.Stylus;
        if (stylus.IsDown)
        {
            return;
        }

        EnsureInRange(contact, report);
        Apply(contact, report);
        stylus.SetDown(true);
        UpdateOver(contact, report.Timestamp);
        RaiseButtonChanges(contact, report);
        UpdateTapCount(contact, report);
        BeginGesture(contact, report);
        InvokePlugIns(contact, StylusPlugInEvent.Down, report.Timestamp);
        var timestamp = report.Timestamp;
        var preview = new StylusDownEventArgs(stylus, timestamp) { RoutedEvent = Stylus.PreviewStylusDownEvent, TapCount = stylus.TapCount };
        var main = new StylusDownEventArgs(stylus, timestamp) { RoutedEvent = Stylus.StylusDownEvent, TapCount = stylus.TapCount };
        var handled = RaisePair(stylus, preview, main);
        FlushProcessed(contact, StylusPlugInEvent.Down);
        StartHoldTimer();
        if (contact.Touch is not null)
        {
            TouchDown(contact, report, handled);
        }
        else if (!handled)
        {
            PromoteDown(contact, report.Position);
        }
    }

    /// <summary>Processes the motion of a pen or touch contact.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    private void Move(PointerContact contact, in HostPointerReport report)
    {
        var stylus = contact.Stylus;
        if (contact.Touch is not null && !stylus.IsDown)
        {
            return;
        }

        EnsureInRange(contact, report);
        Apply(contact, report);
        UpdateOver(contact, report.Timestamp);
        RaiseButtonChanges(contact, report);
        var down = stylus.IsDown;
        if (down)
        {
            InvokePlugIns(contact, StylusPlugInEvent.Move, report.Timestamp);
        }

        var timestamp = report.Timestamp;
        var previewEvent = down ? Stylus.PreviewStylusMoveEvent : Stylus.PreviewStylusInAirMoveEvent;
        var mainEvent = down ? Stylus.StylusMoveEvent : Stylus.StylusInAirMoveEvent;
        var handled = RaisePair(stylus, new(stylus, timestamp) { RoutedEvent = previewEvent }, new(stylus, timestamp) { RoutedEvent = mainEvent });
        FlushProcessed(contact, StylusPlugInEvent.Move);
        MoveGesture(contact, report);
        if (contact.Touch is not null)
        {
            TouchMove(contact, report, handled);
        }
        else if (!handled && (!down || contact.MouseDown))
        {
            PromoteMove(contact, report.Position);
        }
    }

    /// <summary>Processes the release of a pen or touch contact.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    private void Up(PointerContact contact, in HostPointerReport report)
    {
        var stylus = contact.Stylus;
        if (!stylus.IsDown)
        {
            return;
        }

        Apply(contact, report);
        stylus.SetDown(false);
        UpdateOver(contact, report.Timestamp);
        RaiseButtonChanges(contact, report);
        InvokePlugIns(contact, StylusPlugInEvent.Up, report.Timestamp);
        var timestamp = report.Timestamp;
        var handled = RaisePair(stylus, new(stylus, timestamp) { RoutedEvent = Stylus.PreviewStylusUpEvent }, new(stylus, timestamp) { RoutedEvent = Stylus.StylusUpEvent });
        FlushProcessed(contact, StylusPlugInEvent.Up);
        EndGesture(contact, report);
        if (contact.Touch is not null)
        {
            TouchUp(contact, report, handled);
        }
        else if (contact.MouseDown)
        {
            PromoteUp(contact, report.Position);
        }
    }

    /// <summary>Cancels a contact, which ends a press without a release and without a click.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="timestamp">The time of the cancellation.</param>
    private void CancelContact(PointerContact contact, int timestamp)
    {
        var stylus = contact.Stylus;
        if (contact.MouseDown)
        {
            PromoteCancel(contact);
        }

        if (stylus.IsDown)
        {
            stylus.SetDown(false);
        }

        ResetGesture(contact);
        contact.PendingProcessed.Clear();
        if (contact.Touch is null)
        {
            return;
        }

        EndTouch(contact, timestamp);
    }

    /// <summary>Updates the count of consecutive taps of a press, as WPF does.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report of the press.</param>
    private void UpdateTapCount(PointerContact contact, in HostPointerReport report)
    {
        var touch = contact.Touch is not null;
        var barrel = (report.PenState & HostPenState.Barrel) != 0;
        var maximumTime = touch ? TouchDoubleTapTime : StylusDoubleTapTime;
        var maximumDistance = touch ? TouchDoubleTapDistance : StylusDoubleTapDistance;
        var elapsed = Math.Abs(unchecked(report.Timestamp - _lastTapTime));
        var near = Math.Abs(report.Position.X - _lastTapPosition.X) < maximumDistance && Math.Abs(report.Position.Y - _lastTapPosition.Y) < maximumDistance;
        if (elapsed < maximumTime && near && barrel == _lastTapBarrel)
        {
            contact.Stylus.TapCount++;
            return;
        }

        contact.Stylus.TapCount = 1;
        _lastTapTime = report.Timestamp;
        _lastTapPosition = report.Position;
        _lastTapBarrel = barrel;
    }
}
