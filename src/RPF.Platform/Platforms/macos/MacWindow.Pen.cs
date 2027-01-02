// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>The tablet (pen) part of a Cocoa window. Trackpad touches are not touch input and are not mapped.</summary>
internal sealed partial class MacWindow
{
    /// <summary>Stores the state that turns the tablet events into pen packets, which exists once the first tablet event arrived.</summary>
    private MacPenState? _pen;

    /// <summary>Checks whether an event is a mouse event of any button or a mouse movement.</summary>
    /// <param name="type">The event type.</param>
    /// <returns>Whether the event is a mouse event.</returns>
    private static bool IsMouseEvent(NSEventType type) => type is NSEventType.LeftMouseDown or NSEventType.LeftMouseUp or NSEventType.LeftMouseDragged
        or NSEventType.RightMouseDown or NSEventType.RightMouseUp or NSEventType.RightMouseDragged
        or NSEventType.OtherMouseDown or NSEventType.OtherMouseUp or NSEventType.OtherMouseDragged or NSEventType.MouseMoved;

    /// <summary>Checks whether an event comes from a tablet: a proximity event, or a mouse event with tablet point data.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Whether the event is a tablet event.</returns>
    private static bool IsTabletEvent(NSEvent nativeEvent) =>
        nativeEvent.Type == NSEventType.TabletProximity || (IsMouseEvent(nativeEvent.Type) && MacPenState.IsTabletPoint((long)nativeEvent.Subtype));

    /// <summary>Gets what a mouse event with tablet data does to the pen.</summary>
    /// <param name="type">The event type.</param>
    /// <returns>The phase.</returns>
    private static MacPenPhase PhaseOf(NSEventType type) => type switch
    {
        NSEventType.LeftMouseDown => MacPenPhase.Pressed,
        NSEventType.LeftMouseUp => MacPenPhase.Released,
        _ => MacPenPhase.Moved,
    };

    /// <summary>Queues the input an event carries: tablet events become pen packets and the others take the mouse and keyboard path.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Whether the event was input this window consumes.</returns>
    private bool Handle(NSEvent nativeEvent)
    {
        if (BelongsToHostedView(nativeEvent))
        {
            return false;
        }

        return IsTabletEvent(nativeEvent) ? HandleTablet(nativeEvent) : HandleInput(nativeEvent);
    }

    /// <summary>Queues the pen packets of a tablet event.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool HandleTablet(NSEvent nativeEvent)
    {
        var pen = _pen ??= new(Input.Push);
        if (nativeEvent.Type == NSEventType.TabletProximity)
        {
            pen.Proximity(nativeEvent.IsEnteringProximity, (long)nativeEvent.PointingDeviceType, PointerX, PointerY);
            return true;
        }

        Locate(nativeEvent);
        var tilt = nativeEvent.Tilt;
        pen.Point(
            PhaseOf(nativeEvent.Type),
            (long)nativeEvent.PointingDeviceType,
            new(PointerX, PointerY, nativeEvent.Pressure, MacPenState.ToDegrees(tilt.X), MacPenState.ToDegrees(tilt.Y), (ulong)nativeEvent.ButtonMask));
        return true;
    }
}
