// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks that an output keeps its position, its rotation and its logical size from the events of the compositor.</summary>
public sealed class OutputGeometryTests
{
    /// <summary>The byte size of a protocol word.</summary>
    private const int WordBytes = sizeof(uint);

    /// <summary>The geometry event opcode.</summary>
    private const int GeometryEvent = 0;

    /// <summary>The mode event opcode.</summary>
    private const int ModeEvent = 1;

    /// <summary>The done event opcode.</summary>
    private const int DoneEvent = 2;

    /// <summary>The scale event opcode.</summary>
    private const int ScaleEvent = 3;

    /// <summary>The flag of the mode event that marks the current mode.</summary>
    private const uint CurrentMode = 1;

    /// <summary>The wl_output.transform value of a quarter turn.</summary>
    private const int QuarterTurn = 1;

    /// <summary>The width of a 4K mode in pixels.</summary>
    private const int FourKWidth = 3840;

    /// <summary>The height of a 4K mode in pixels.</summary>
    private const int FourKHeight = 2160;

    /// <summary>The width of the 4K mode in logical units at a scale of two.</summary>
    private const int HalfWidth = 1920;

    /// <summary>The height of the 4K mode in logical units at a scale of two.</summary>
    private const int HalfHeight = 1080;

    /// <summary>The scale the tests give the output.</summary>
    private const int Scale = 2;

    /// <summary>The position of the output the tests give.</summary>
    private const int Left = 1920;

    /// <summary>The physical size of the output the tests give, in millimeters.</summary>
    private const int PhysicalSize = 600;

    /// <summary>The refresh rate of the mode the tests give, in millihertz.</summary>
    private const int Refresh = 60_000;

    /// <summary>The geometry gives the position and the mode and scale give the size in logical units.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PositionAndLogicalSizeFollowTheEvents()
    {
        using var connection = NewConnection();
        var output = new WlOutput(connection);

        Dispatch(output, GeometryEvent, Geometry(Left, 0, 0));
        Dispatch(output, ModeEvent, Mode(FourKWidth, FourKHeight));
        Dispatch(output, ScaleEvent, Words(Scale));

        await Assert.That(output.X).IsEqualTo(Left);
        await Assert.That(output.Y).IsEqualTo(0);
        await Assert.That(output.LogicalWidth).IsEqualTo(HalfWidth);
        await Assert.That(output.LogicalHeight).IsEqualTo(HalfHeight);
    }

    /// <summary>An output rotated by a quarter turn swaps its width and height.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuarterTurnSwapsWidthAndHeight()
    {
        using var connection = NewConnection();
        var output = new WlOutput(connection);

        Dispatch(output, GeometryEvent, Geometry(0, 0, QuarterTurn));
        Dispatch(output, ModeEvent, Mode(HalfHeight, HalfWidth));

        await Assert.That(output.LogicalWidth).IsEqualTo(HalfWidth);
        await Assert.That(output.LogicalHeight).IsEqualTo(HalfHeight);
    }

    /// <summary>The output has no logical size until the compositor sends its mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SizeIsZeroBeforeTheMode()
    {
        using var connection = NewConnection();
        var output = new WlOutput(connection);

        await Assert.That(output.LogicalWidth).IsEqualTo(0);
        await Assert.That(output.LogicalHeight).IsEqualTo(0);
    }

    /// <summary>The done event tells the owner of the output that a group of changes is complete.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DoneCallsTheChangeCallback()
    {
        using var connection = NewConnection();
        var changes = 0;
        var output = new WlOutput(connection) { Changed = () => changes++ };

        Dispatch(output, ModeEvent, Mode(FourKWidth, FourKHeight));
        await Assert.That(changes).IsEqualTo(0);
        Dispatch(output, DoneEvent, []);

        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>Creates a connection that records requests without a compositor.</summary>
    /// <returns>The connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>Delivers an event to an output.</summary>
    /// <param name="output">The output.</param>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="body">The arguments of the event.</param>
    private static void Dispatch(WlOutput output, int opcode, byte[] body)
    {
        var reader = new WireReader(body);
        output.Dispatch(opcode, ref reader);
    }

    /// <summary>Encodes integer arguments.</summary>
    /// <param name="values">The arguments.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Words(params int[] values)
    {
        var bytes = new byte[values.Length * WordBytes];
        for (var index = 0; index < values.Length; index++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(index * WordBytes), values[index]);
        }

        return bytes;
    }

    /// <summary>Encodes the arguments of a mode event: the flags, the size and the refresh rate.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Mode(int width, int height) => Words(unchecked((int)CurrentMode), width, height, Refresh);

    /// <summary>Encodes the arguments of a geometry event, with an empty make and a model.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="transform">The transform.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Geometry(int x, int y, int transform)
    {
        var head = Words(x, y, PhysicalSize, PhysicalSize, 0);
        var make = EncodeString("Make");
        var model = EncodeString("Model");
        return [.. head, .. make, .. model, .. Words(transform)];
    }

    /// <summary>Encodes a string argument: its length with the terminating NUL, then the bytes padded to a whole word.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    private static byte[] EncodeString(string text)
    {
        var content = Encoding.UTF8.GetBytes(text);
        var length = content.Length + 1;
        var padded = (length + WordBytes - 1) / WordBytes * WordBytes;
        var bytes = new byte[WordBytes + padded];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, length);
        content.CopyTo(bytes, WordBytes);
        return bytes;
    }
}
