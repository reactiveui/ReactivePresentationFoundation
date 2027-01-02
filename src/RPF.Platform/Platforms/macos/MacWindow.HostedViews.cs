// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>Leaves the input of hosted views to AppKit, as a child window on Windows receives its own input.</summary>
internal sealed partial class MacWindow
{
    /// <summary>Whether the button that is held went down over a hosted view, which then also receives the drag and the release.</summary>
    private bool _hostedPress;

    /// <summary>Whether the pointer was last over a hosted view.</summary>
    private bool _pointerOverHosted;

    /// <summary>Checks whether an event moves the held pointer or ends the press.</summary>
    /// <param name="type">The event type.</param>
    /// <returns>Whether the event belongs to the view under the press.</returns>
    private static bool IsDragOrRelease(NSEventType type) =>
        type is NSEventType.LeftMouseDragged or NSEventType.RightMouseDragged or NSEventType.OtherMouseDragged
            or NSEventType.LeftMouseUp or NSEventType.RightMouseUp or NSEventType.OtherMouseUp;

    /// <summary>Checks whether an event presses a mouse button.</summary>
    /// <param name="type">The event type.</param>
    /// <returns>Whether a button goes down.</returns>
    private static bool IsPress(NSEventType type) => type is NSEventType.LeftMouseDown or NSEventType.RightMouseDown or NSEventType.OtherMouseDown;

    /// <summary>Checks whether an event goes to a hosted view instead of the content of the window.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Whether AppKit alone handles the event.</returns>
    private bool BelongsToHostedView(NSEvent nativeEvent)
    {
        if (_view is null)
        {
            return false;
        }

        var type = nativeEvent.Type;
        if (IsKeyboardEvent(type))
        {
            return _view.HostedViewHasKeyboard();
        }

        return IsDragOrRelease(type) ? _hostedPress : IsPointerOverHosted(type, nativeEvent);
    }

    /// <summary>Checks whether a press, a move or a turn of the wheel is over a hosted view, and ends the hover of the content when it is.</summary>
    /// <param name="type">The event type.</param>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Whether a hosted view is under the pointer.</returns>
    private bool IsPointerOverHosted(NSEventType type, NSEvent nativeEvent)
    {
        var press = IsPress(type);
        if (!press && type is not (NSEventType.MouseMoved or NSEventType.ScrollWheel))
        {
            return false;
        }

        var hosted = _view!.IsHostedViewAt(nativeEvent.LocationInWindow);
        if (press)
        {
            _hostedPress = hosted;
        }

        if (hosted && !_pointerOverHosted)
        {
            _ = PointerLeft();
        }

        _pointerOverHosted = hosted;
        return hosted;
    }
}
