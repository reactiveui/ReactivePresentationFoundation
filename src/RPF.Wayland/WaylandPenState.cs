// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;

namespace RPF.Wayland;

/// <summary>Collects the events of a tablet tool until the compositor ends a frame, and turns each frame into host pen samples.</summary>
/// <param name="emit">Receives the samples in order.</param>
internal sealed class WaylandPenState(Action<WaylandPenSample> emit)
{
    /// <summary>The tool type value of an eraser, which makes the pen inverted.</summary>
    internal const uint EraserType = 0x141;

    /// <summary>The Linux button code of the first barrel button.</summary>
    internal const uint StylusButton = 0x14b;

    /// <summary>The Linux button code of the second barrel button.</summary>
    internal const uint SecondStylusButton = 0x14c;

    /// <summary>The highest pressure value the compositor reports.</summary>
    private const float MaximumPressure = 65535F;

    /// <summary>The tool type.</summary>
    private uint _type;

    /// <summary>The position in surface units.</summary>
    private (double X, double Y) _position;

    /// <summary>The pressure from 0 to 1.</summary>
    private float _pressure;

    /// <summary>The tilt along x and y in degrees.</summary>
    private (float X, float Y) _tilt;

    /// <summary>The number of barrel buttons that are held.</summary>
    private int _barrelButtons;

    /// <summary>Whether the tool is in the range of the tablet.</summary>
    private bool _inRange;

    /// <summary>Whether the frame holds a proximity entry.</summary>
    private bool _entered;

    /// <summary>Whether the frame holds a proximity exit.</summary>
    private bool _left;

    /// <summary>Whether the frame holds a touch of the tablet.</summary>
    private bool _pressedDown;

    /// <summary>Whether the frame holds a release from the tablet.</summary>
    private bool _liftedUp;

    /// <summary>Whether the frame holds a change of the position, pressure, tilt or buttons.</summary>
    private bool _changed;

    /// <summary>Records the type of the tool.</summary>
    /// <param name="type">The type value of the protocol.</param>
    internal void SetType(uint type) => _type = type;

    /// <summary>Records that the tool came into range.</summary>
    internal void ProximityIn()
    {
        _entered = true;
        _left = false;
    }

    /// <summary>Records that the tool left the range.</summary>
    internal void ProximityOut()
    {
        _left = true;
        _entered = false;
    }

    /// <summary>Records that the tool touched the tablet.</summary>
    internal void Down() => _pressedDown = true;

    /// <summary>Records that the tool left the surface of the tablet.</summary>
    internal void Up() => _liftedUp = true;

    /// <summary>Records the position of the tool.</summary>
    /// <param name="x">The x position in surface units.</param>
    /// <param name="y">The y position in surface units.</param>
    internal void Move(double x, double y)
    {
        _position = (x, y);
        _changed = true;
    }

    /// <summary>Records the pressure of the tool.</summary>
    /// <param name="raw">The pressure from 0 to 65535.</param>
    internal void SetPressure(uint raw)
    {
        _pressure = Math.Min(raw / MaximumPressure, 1F);
        _changed = true;
    }

    /// <summary>Records the tilt of the tool.</summary>
    /// <param name="x">The tilt along x in degrees.</param>
    /// <param name="y">The tilt along y in degrees.</param>
    internal void SetTilt(double x, double y)
    {
        _tilt = ((float)x, (float)y);
        _changed = true;
    }

    /// <summary>Records a button of the tool; the barrel buttons make the pen report its barrel button.</summary>
    /// <param name="button">The Linux button code.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    internal void SetButton(uint button, bool pressed)
    {
        if (button is not (StylusButton or SecondStylusButton))
        {
            return;
        }

        _barrelButtons = Math.Max(0, _barrelButtons + (pressed ? 1 : -1));
        _changed = true;
    }

    /// <summary>Ends a frame and emits the samples of its events: a proximity entry, then changes of the state, a touch or a release, and a proximity exit last.</summary>
    internal void Frame()
    {
        if (_entered)
        {
            _inRange = true;
            Emit(InputPacket.PointerProximityEntered, _pressure);
        }
        else if (_changed && _inRange)
        {
            Emit(InputPacket.PointerMoved, _pressure);
        }

        if (_pressedDown && _inRange)
        {
            Emit(InputPacket.PointerPressed, _pressure);
        }

        if (_liftedUp && _inRange)
        {
            Emit(InputPacket.PointerReleased, 0);
        }

        if (_left && _inRange)
        {
            _inRange = false;
            Emit(InputPacket.PointerProximityLeft, 0);
        }

        _entered = false;
        _left = false;
        _pressedDown = false;
        _liftedUp = false;
        _changed = false;
    }

    /// <summary>Emits one sample of the current state.</summary>
    /// <param name="kind">The pointer kind.</param>
    /// <param name="pressure">The pressure of the sample.</param>
    private void Emit(uint kind, float pressure)
    {
        var flags = (_type == EraserType ? InputPacket.PenInverted : 0) | (_barrelButtons > 0 ? InputPacket.PenBarrel : 0);
        emit(new(kind, _position.X, _position.Y, pressure, _tilt.X, _tilt.Y, flags));
    }
}
