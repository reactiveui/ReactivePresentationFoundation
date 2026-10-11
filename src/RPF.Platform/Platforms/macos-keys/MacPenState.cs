// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Input;

namespace RPF.Platform.MacOS;

/// <summary>Turns the tablet events of a macOS window into pen packets of the host, without calling AppKit; macOS has no touch screen, and trackpad touches are not touch input.</summary>
/// <param name="emit">Receives the packets in order.</param>
internal sealed class MacPenState(Action<InputPacket> emit)
{
    /// <summary>The <c>NSEventSubtypeTabletPoint</c> value.</summary>
    internal const long TabletPointSubtype = 1;

    /// <summary>The <c>NSPointingDeviceTypeEraser</c> value.</summary>
    internal const long EraserDeviceType = 3;

    /// <summary>The bits of an <c>NSEventButtonMask</c> that the lower and the upper side button of a pen set.</summary>
    internal const ulong BarrelButtonMask = 0x6;

    /// <summary>The degrees that a tilt of one covers: the tilt of AppKit runs from -1 to 1.</summary>
    internal const float DegreesPerTilt = 90F;

    /// <summary>The host button of a tip press and release.</summary>
    private const uint TipButton = 1;

    /// <summary>Stores whether the pen is in the range of the tablet.</summary>
    private bool _inRange;

    /// <summary>Stores whether the pen touches the tablet.</summary>
    private bool _down;

    /// <summary>Stores whether the eraser end is the active end.</summary>
    private bool _eraser;

    /// <summary>Checks whether a mouse event of AppKit carries tablet data.</summary>
    /// <param name="subtype">The <c>NSEventSubtype</c> value of the event.</param>
    /// <returns>Whether the event is a tablet point.</returns>
    internal static bool IsTabletPoint(long subtype) => subtype == TabletPointSubtype;

    /// <summary>Converts the tilt of AppKit to degrees.</summary>
    /// <param name="tilt">The tilt from -1 to 1.</param>
    /// <returns>The tilt in degrees from -90 to 90.</returns>
    internal static float ToDegrees(double tilt) => (float)(Math.Clamp(tilt, -1.0, 1.0) * DegreesPerTilt);

    /// <summary>Handles a proximity event of the tablet.</summary>
    /// <param name="entering">Whether the pen came into range.</param>
    /// <param name="pointingDeviceType">The <c>NSPointingDeviceType</c> value of the event.</param>
    /// <param name="x">The latest pointer x position in client pixels.</param>
    /// <param name="y">The latest pointer y position in client pixels.</param>
    internal void Proximity(bool entering, long pointingDeviceType, float x, float y)
    {
        if (entering)
        {
            _eraser = pointingDeviceType == EraserDeviceType;
            EnterRange(x, y, 0, 0, 0);
            return;
        }

        if (!_inRange)
        {
            return;
        }

        if (_down)
        {
            _down = false;
            Emit(InputPacket.PointerReleased, x, y, 0, 0, 0, 0);
        }

        _inRange = false;
        Emit(InputPacket.PointerProximityLeft, x, y, 0, 0, 0, 0);
    }

    /// <summary>Handles a mouse event that carries tablet data.</summary>
    /// <param name="phase">What the event does: press, release or move.</param>
    /// <param name="pointingDeviceType">The <c>NSPointingDeviceType</c> value of the event.</param>
    /// <param name="point">The state of the pen in the event.</param>
    internal void Point(MacPenPhase phase, long pointingDeviceType, in MacPenPoint point)
    {
        _eraser = pointingDeviceType == EraserDeviceType;
        var barrel = (point.ButtonMask & BarrelButtonMask) != 0 ? InputPacket.PenBarrel : 0U;
        EnterRange(point.X, point.Y, point.Pressure, point.TiltX, point.TiltY, barrel);
        if (phase == MacPenPhase.Pressed)
        {
            _down = true;
            Emit(InputPacket.PointerPressed, point.X, point.Y, point.Pressure, point.TiltX, point.TiltY, barrel);
            return;
        }

        if (phase == MacPenPhase.Released)
        {
            _down = false;
            Emit(InputPacket.PointerReleased, point.X, point.Y, 0, point.TiltX, point.TiltY, barrel);
            return;
        }

        Emit(InputPacket.PointerMoved, point.X, point.Y, point.Pressure, point.TiltX, point.TiltY, barrel);
    }

    /// <summary>Brings the pen into range when it is not, which a tablet that sends no proximity event needs.</summary>
    /// <param name="x">The x position in client pixels.</param>
    /// <param name="y">The y position in client pixels.</param>
    /// <param name="pressure">The pressure.</param>
    /// <param name="tiltX">The tilt along x in degrees.</param>
    /// <param name="tiltY">The tilt along y in degrees.</param>
    /// <param name="barrel">The barrel flag of the pen.</param>
    private void EnterRange(float x, float y, float pressure, float tiltX, float tiltY, uint barrel = 0)
    {
        if (_inRange)
        {
            return;
        }

        _inRange = true;
        Emit(InputPacket.PointerProximityEntered, x, y, pressure, tiltX, tiltY, barrel);
    }

    /// <summary>Emits one pen packet.</summary>
    /// <param name="kind">The pointer kind.</param>
    /// <param name="x">The x position in client pixels.</param>
    /// <param name="y">The y position in client pixels.</param>
    /// <param name="pressure">The pressure from 0 to 1.</param>
    /// <param name="tiltX">The tilt along x in degrees.</param>
    /// <param name="tiltY">The tilt along y in degrees.</param>
    /// <param name="barrel">The barrel flag of the pen.</param>
    private void Emit(uint kind, float x, float y, float pressure, float tiltX, float tiltY, uint barrel) => emit(new()
    {
        Category = InputPacket.PointerCategory,
        Kind = kind,
        X = x,
        Y = y,
        Button = kind is InputPacket.PointerPressed or InputPacket.PointerReleased ? TipButton : 0,
        Device = InputPacket.DevicePen,
        PointerId = 0,
        Pressure = pressure,
        TiltX = tiltX,
        TiltY = tiltY,
        PenFlags = barrel | (_eraser ? InputPacket.PenInverted : 0U),
    });
}
