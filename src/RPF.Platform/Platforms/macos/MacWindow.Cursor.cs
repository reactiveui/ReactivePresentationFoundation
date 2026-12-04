// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Shows the mouse cursor over the content of the window.</summary>
internal sealed partial class MacWindow
{
    /// <summary>The predefined cursor shown over the content.</summary>
    private CursorType _cursor = CursorType.Arrow;

    /// <summary>Whether the pointer is hidden by this window.</summary>
    private bool _pointerHidden;

    /// <summary>The cursors made of the images of a custom cursor file, or null when the window shows a predefined cursor.</summary>
    private NSCursor[]? _customCursors;

    /// <summary>The steps of the custom cursor.</summary>
    private DecodedCursor _customSteps;

    /// <summary>The step of the custom cursor that is shown.</summary>
    private int _customStep;

    /// <summary>The timer that moves an animated custom cursor on.</summary>
    private NSTimer? _customTimer;

    /// <summary>Chooses the cursor shown over the content and shows it at once.</summary>
    /// <param name="type">The predefined cursor kind.</param>
    internal void SetCursor(CursorType type)
    {
        StopCustomCursor();
        _cursor = type;
        ApplyCursor();
    }

    /// <summary>Chooses a cursor made of the images of a cursor file and shows it at once.</summary>
    /// <param name="cursor">The decoded cursor file.</param>
    /// <returns>Whether the cursor was made.</returns>
    internal bool SetCustomCursor(DecodedCursor cursor)
    {
        var cursors = new NSCursor[cursor.Frames.Length];
        for (var index = 0; index < cursors.Length; index++)
        {
            var frame = cursor.Frames[index];
            var image = MacBgraImage.Create(frame.Width, frame.Height, frame.Bgra);
            if (image is null)
            {
                return false;
            }

            var hotspot = MacCursorRules.Hotspot(frame);
            cursors[index] = new NSCursor(image, new CGPoint(hotspot.X, hotspot.Y));
        }

        StopCustomCursor();
        _customCursors = cursors;
        _customSteps = cursor;
        _customStep = 0;
        ApplyCursor();
        ScheduleCustomStep();
        return true;
    }

    /// <summary>Shows the chosen cursor, which AppKit resets whenever the pointer moves over a view without cursor rectangles.</summary>
    private void ApplyCursor()
    {
        if (_customCursors is { } customs)
        {
            ReleasePointer();
            customs[_customSteps.Sequence[_customStep]].Set();
            return;
        }

        var cursor = MacCursors.CursorOf(_cursor);
        if (cursor is null)
        {
            if (!_pointerHidden)
            {
                NSCursor.Hide();
                _pointerHidden = true;
            }

            return;
        }

        ReleasePointer();
        cursor.Set();
    }

    /// <summary>Shows the pointer again when this window hid it.</summary>
    private void ReleasePointer()
    {
        if (!_pointerHidden)
        {
            return;
        }

        NSCursor.Unhide();
        _pointerHidden = false;
    }

    /// <summary>Forgets the custom cursor and stops its animation.</summary>
    private void StopCustomCursor()
    {
        _customTimer?.Invalidate();
        _customTimer = null;
        _customCursors = null;
    }

    /// <summary>Arranges for an animated custom cursor to show its next step when the current one has been shown for its time.</summary>
    private void ScheduleCustomStep()
    {
        if (!_customSteps.IsAnimated)
        {
            return;
        }

        var delay = TimeSpan.FromMilliseconds(_customSteps.DelaysMilliseconds[_customStep]);
        _customTimer = NSTimer.CreateScheduledTimer(delay, timer => AdvanceCustomStep(timer));
    }

    /// <summary>Shows the next step of the custom cursor.</summary>
    /// <param name="timer">The timer that fired.</param>
    private void AdvanceCustomStep(NSTimer timer)
    {
        if (!ReferenceEquals(timer, _customTimer) || _customCursors is null)
        {
            return;
        }

        _customStep = MacCursorRules.NextStep(_customStep, _customSteps.Sequence.Length);
        ApplyCursor();
        ScheduleCustomStep();
    }
}
