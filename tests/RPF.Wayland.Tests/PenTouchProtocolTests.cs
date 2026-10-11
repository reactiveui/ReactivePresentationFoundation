// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Platform.Input;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Verifies the decoding of the touch and tablet protocols and the framing of the tablet tool events without requiring a compositor.</summary>
public sealed class PenTouchProtocolTests
{
    /// <summary>The wl_touch down event opcode.</summary>
    private const int TouchDown = 0;

    /// <summary>The wl_touch up event opcode.</summary>
    private const int TouchUp = 1;

    /// <summary>The wl_touch motion event opcode.</summary>
    private const int TouchMotion = 2;

    /// <summary>The wl_touch frame event opcode.</summary>
    private const int TouchFrame = 3;

    /// <summary>The wl_touch cancel event opcode.</summary>
    private const int TouchCancel = 4;

    /// <summary>The number of binary fraction bits of a wire fixed point number.</summary>
    private const int FixedShift = 8;

    /// <summary>The zwp_tablet_tool_v2 proximity_in event opcode.</summary>
    private const int ToolProximityIn = 6;

    /// <summary>The zwp_tablet_tool_v2 proximity_out event opcode.</summary>
    private const int ToolProximityOut = 7;

    /// <summary>The zwp_tablet_tool_v2 down event opcode.</summary>
    private const int ToolDown = 8;

    /// <summary>The zwp_tablet_tool_v2 up event opcode.</summary>
    private const int ToolUp = 9;

    /// <summary>The zwp_tablet_tool_v2 motion event opcode.</summary>
    private const int ToolMotion = 10;

    /// <summary>The zwp_tablet_tool_v2 pressure event opcode.</summary>
    private const int ToolPressure = 11;

    /// <summary>The zwp_tablet_tool_v2 tilt event opcode.</summary>
    private const int ToolTilt = 13;

    /// <summary>The zwp_tablet_tool_v2 button event opcode.</summary>
    private const int ToolButton = 17;

    /// <summary>The zwp_tablet_tool_v2 frame event opcode.</summary>
    private const int ToolFrame = 18;

    /// <summary>The zwp_tablet_tool_v2 type event opcode.</summary>
    private const int ToolType = 0;

    /// <summary>The zwp_tablet_seat_v2 tool_added event opcode.</summary>
    private const int ToolAdded = 1;

    /// <summary>The serial of the events.</summary>
    private const uint Serial = 9;

    /// <summary>The identifier of a surface.</summary>
    private const uint Surface = 12;

    /// <summary>The identifier of a touch contact.</summary>
    private const int Contact = 3;

    /// <summary>The identifier that the compositor allocated for a tool.</summary>
    private const uint ToolId = 0xff000001;

    /// <summary>The position of the events in surface units.</summary>
    private const double PositionX = 10.5;

    /// <summary>The vertical position of the events in surface units.</summary>
    private const double PositionY = 20.25;

    /// <summary>The pressure value that is the highest the compositor reports.</summary>
    private const uint MaximumRawPressure = 65_535;

    /// <summary>The pressure value that is about half of the highest.</summary>
    private const uint HalfRawPressure = 32_768;

    /// <summary>The tolerance of a pressure comparison.</summary>
    private const float PressureTolerance = 0.001F;

    /// <summary>The Linux code of the barrel button.</summary>
    private const uint BarrelButton = 0x14b;

    /// <summary>The Linux code of a button that is not a barrel button.</summary>
    private const uint OtherButton = 0x110;

    /// <summary>The tool type of a pen.</summary>
    private const uint PenType = 0x140;

    /// <summary>The tilt in degrees.</summary>
    private const double Tilt = -12.5;

    /// <summary>The number of events a full stroke emits.</summary>
    private const int StrokeSamples = 4;

    /// <summary>The wl_touch events reach their handlers with the contact id, the surface and the position, and a released touch ignores them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TouchEventsAreDecoded()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified));
        var touch = new WlTouch(connection);
        var log = new List<string>();
        touch.Down = (id, surface, x, y) => log.Add($"down {id} {surface} {x} {y}");
        touch.Motion = (id, x, y) => log.Add($"motion {id} {x} {y}");
        touch.Up = id => log.Add($"up {id}");
        touch.FrameEnded = () => log.Add("frame");
        touch.Canceled = () => log.Add("cancel");

        Dispatch(touch, TouchDown, Serial, 0, Surface, unchecked((uint)Contact), Fixed(PositionX), Fixed(PositionY));
        Dispatch(touch, TouchMotion, 0, unchecked((uint)Contact), Fixed(PositionY), Fixed(PositionX));
        Dispatch(touch, TouchUp, Serial, 0, unchecked((uint)Contact));
        Dispatch(touch, TouchFrame);
        Dispatch(touch, TouchCancel);
        touch.Release(1);
        Dispatch(touch, TouchFrame);

        await Assert.That(string.Join("|", log)).IsEqualTo("down 3 12 10.5 20.25|motion 3 20.25 10.5|up 3|frame|cancel");
        await Assert.That(connection.InputSerial).IsEqualTo(Serial);
    }

    /// <summary>The zwp_tablet_tool_v2 events reach their handlers with their values, and a released tool ignores them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ToolEventsAreDecoded()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified));
        var tool = new ZwpTabletToolV2(connection, ToolId);
        var log = new List<string>();
        tool.TypeReported = type => log.Add($"type {type}");
        tool.ProximityEntered = surface => log.Add($"in {surface}");
        tool.ProximityLeft = () => log.Add("out");
        tool.Down = () => log.Add("down");
        tool.Up = () => log.Add("up");
        tool.Moved = (x, y) => log.Add($"move {x} {y}");
        tool.PressureChanged = pressure => log.Add($"pressure {pressure}");
        tool.Tilted = (x, y) => log.Add($"tilt {x} {y}");
        tool.ButtonChanged = (button, pressed) => log.Add($"button {button} {pressed}");
        tool.FrameEnded = () => log.Add("frame");

        Dispatch(tool, ToolType, PenType);
        Dispatch(tool, ToolProximityIn, Serial, 1, Surface);
        Dispatch(tool, ToolDown, Serial);
        Dispatch(tool, ToolMotion, Fixed(PositionX), Fixed(PositionY));
        Dispatch(tool, ToolPressure, HalfRawPressure);
        Dispatch(tool, ToolTilt, Fixed(Tilt), Fixed(PositionX));
        Dispatch(tool, ToolButton, Serial, BarrelButton, 1);
        Dispatch(tool, ToolFrame, 0);
        Dispatch(tool, ToolUp);
        Dispatch(tool, ToolProximityOut);
        tool.Release();
        Dispatch(tool, ToolFrame, 0);

        await Assert.That(string.Join("|", log)).IsEqualTo(
            "type 320|in 12|down|move 10.5 20.25|pressure 32768|tilt -12.5 10.5|button 331 True|frame|up|out");
    }

    /// <summary>A tool that the tablet seat announces is registered and handed to the handler.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AnnouncedToolsAreRegistered()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified));
        var seat = new ZwpTabletSeatV2(connection);
        uint announced = 0;
        seat.ToolAdded = tool => announced = tool.Id;

        Dispatch(seat, ToolAdded, ToolId);

        await Assert.That(announced).IsEqualTo(ToolId);
    }

    /// <summary>The frames of a tool become a proximity entry, moves, a press, a release and a proximity exit, in this order and with the normalized pressure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FramesBecomeHostSamples()
    {
        var samples = new List<WaylandPenSample>();
        var state = new WaylandPenState(samples.Add);

        state.SetType(PenType);
        state.ProximityIn();
        state.Move(PositionX, PositionY);
        state.Frame();
        state.Move(PositionX + 1, PositionY);
        state.SetPressure(MaximumRawPressure);
        state.SetTilt(Tilt, PositionX);
        state.Down();
        state.Frame();
        state.Up();
        state.ProximityOut();
        state.Frame();

        await Assert.That(samples.Count).IsEqualTo(StrokeSamples + 1);
        await Assert.That(samples[0].Kind).IsEqualTo(InputPacket.PointerProximityEntered);
        await Assert.That(samples[1].Kind).IsEqualTo(InputPacket.PointerMoved);
        await Assert.That(samples[2].Kind).IsEqualTo(InputPacket.PointerPressed);
        await Assert.That(samples[2].Pressure).IsEqualTo(1F).Within(PressureTolerance);
        await Assert.That(samples[2].TiltX).IsEqualTo((float)Tilt);
        await Assert.That(samples[3].Kind).IsEqualTo(InputPacket.PointerReleased);
        await Assert.That(samples[3].Pressure).IsEqualTo(0F);
        await Assert.That(samples[4].Kind).IsEqualTo(InputPacket.PointerProximityLeft);
        await Assert.That(samples[0].X).IsEqualTo(PositionX);
        await Assert.That(samples[1].X).IsEqualTo(PositionX + 1);
    }

    /// <summary>The eraser type inverts the pen, a barrel button sets the barrel flag until it is released, and other buttons are ignored.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EraserAndBarrelButtonsSetThePenFlags()
    {
        var samples = new List<WaylandPenSample>();
        var state = new WaylandPenState(samples.Add);

        state.SetType(WaylandPenState.EraserType);
        state.ProximityIn();
        state.Frame();
        state.SetButton(BarrelButton, true);
        state.Frame();
        state.SetButton(OtherButton, true);
        state.Frame();
        state.SetButton(BarrelButton, false);
        state.Frame();

        await Assert.That(samples.Count).IsEqualTo(StrokeSamples - 1);
        await Assert.That(samples[0].Flags).IsEqualTo(InputPacket.PenInverted);
        await Assert.That(samples[1].Flags).IsEqualTo(InputPacket.PenInverted | InputPacket.PenBarrel);
        await Assert.That(samples[2].Flags).IsEqualTo(InputPacket.PenInverted);
    }

    /// <summary>Events outside the range of the tablet and frames without changes emit nothing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EventsOutsideTheRangeAreIgnored()
    {
        var samples = new List<WaylandPenSample>();
        var state = new WaylandPenState(samples.Add);

        state.Move(PositionX, PositionY);
        state.Down();
        state.Frame();
        state.Frame();

        await Assert.That(samples.Count).IsEqualTo(0);
    }

    /// <summary>Converts a number to the fixed point encoding of the wire.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The encoded word.</returns>
    private static uint Fixed(double value) => unchecked((uint)(int)Math.Round(value * (1 << FixedShift)));

    /// <summary>Dispatches an event whose arguments are 32 bit words.</summary>
    /// <param name="target">The object that receives the event.</param>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="words">The words of the arguments.</param>
    private static void Dispatch(WaylandObject target, int opcode, params uint[] words)
    {
        var bytes = new byte[words.Length * sizeof(uint)];
        for (var index = 0; index < words.Length; index++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(index * sizeof(uint)), words[index]);
        }

        var reader = new WireReader(bytes);
        target.Dispatch(opcode, ref reader);
    }
}
