// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks the wire encoding of the xdg-decoration requests and events, and the limits that fix the size of a window.</summary>
public sealed class DecorationProtocolTests
{
    /// <summary>The byte size of a protocol word.</summary>
    private const int WordBytes = sizeof(uint);

    /// <summary>The byte size of a protocol header.</summary>
    private const int HeaderBytes = 2 * WordBytes;

    /// <summary>The mask of the opcode in the header.</summary>
    private const uint OpcodeMask = 0xFFFF;

    /// <summary>The number of words of a request with two arguments.</summary>
    private const int TwoArguments = 2;

    /// <summary>The number of words of a request with three arguments.</summary>
    private const int ThreeArguments = 3;

    /// <summary>The resize request opcode.</summary>
    private const uint ResizeOpcode = 6;

    /// <summary>The serial of the press that starts the resize.</summary>
    private const uint ResizeSerial = 57;

    /// <summary>The xdg_toplevel resize_edge value of the bottom right corner.</summary>
    private const uint BottomRightEdge = 10;

    /// <summary>The get_toplevel_decoration request opcode.</summary>
    private const uint GetToplevelDecorationOpcode = 1;

    /// <summary>The set_mode request opcode.</summary>
    private const uint SetModeOpcode = 1;

    /// <summary>The unset_mode request opcode.</summary>
    private const uint UnsetModeOpcode = 2;

    /// <summary>The configure event opcode.</summary>
    private const int ConfigureEvent = 0;

    /// <summary>The set_min_size request opcode.</summary>
    private const uint SetMinSizeOpcode = 8;

    /// <summary>The set_max_size request opcode.</summary>
    private const uint SetMaxSizeOpcode = 7;

    /// <summary>The commit request opcode.</summary>
    private const uint CommitOpcode = 6;

    /// <summary>The number of bytes of a size request.</summary>
    private const int SizeRequestBytes = HeaderBytes + (TwoArguments * WordBytes);

    /// <summary>The minimum width of the limits that are sent again.</summary>
    private const int MinimumWidth = 100;

    /// <summary>The minimum height of the limits that are sent again.</summary>
    private const int MinimumHeight = 80;

    /// <summary>The maximum width of the limits that are sent again.</summary>
    private const int MaximumWidth = 400;

    /// <summary>The maximum height of the limits that are sent again.</summary>
    private const int MaximumHeight = 300;

    /// <summary>The get_toplevel_decoration request carries the new decoration id and the toplevel.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ManagerRequestsTheDecorationOfAToplevel()
    {
        using var connection = NewConnection();
        var manager = new ZxdgDecorationManagerV1(connection);
        var toplevel = new XdgToplevel(connection);

        var decoration = manager.GetToplevelDecoration(toplevel);
        var request = connection.Writer.Written.ToArray();

        await Assert.That(request.Length).IsEqualTo(HeaderBytes + (TwoArguments * WordBytes));
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request)).IsEqualTo(manager.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(GetToplevelDecorationOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes))).IsEqualTo(decoration.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(toplevel.Id);
    }

    /// <summary>The mode requests carry the mode number of the protocol.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ModeRequestsCarryTheModeNumber()
    {
        using var connection = NewConnection();
        var decoration = new ZxdgToplevelDecorationV1(connection);

        decoration.SetMode(ZxdgToplevelDecorationV1.ServerSide);
        decoration.SetMode(ZxdgToplevelDecorationV1.ClientSide);
        decoration.UnsetMode();
        var written = connection.Writer.Written.ToArray();
        const int Second = HeaderBytes + WordBytes;
        const int Third = Second + HeaderBytes + WordBytes;

        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(SetModeOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(HeaderBytes))).IsEqualTo(ZxdgToplevelDecorationV1.ServerSide);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(Second + WordBytes)) & OpcodeMask).IsEqualTo(SetModeOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(Second + HeaderBytes))).IsEqualTo(ZxdgToplevelDecorationV1.ClientSide);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(Third + WordBytes)) & OpcodeMask).IsEqualTo(UnsetModeOpcode);
    }

    /// <summary>The configure event records the mode the compositor chose.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfigureRecordsTheMode()
    {
        using var connection = NewConnection();
        var decoration = new ZxdgToplevelDecorationV1(connection);
        var bytes = new byte[WordBytes];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, ZxdgToplevelDecorationV1.ServerSide);

        var reader = new WireReader(bytes);
        decoration.Dispatch(ConfigureEvent, ref reader);

        await Assert.That(decoration.Mode).IsEqualTo(ZxdgToplevelDecorationV1.ServerSide);
    }

    /// <summary>Resending the limits after a fixed size restores them, and without earlier limits removes every limit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResendRestoresTheCommittedLimits()
    {
        using var connection = NewConnection();
        var toplevel = new XdgToplevel(connection);
        var surface = new WlSurface(connection);
        var constraints = new WaylandSizeConstraints();
        _ = constraints.Apply(toplevel, surface, MinimumWidth, MinimumHeight, MaximumWidth, MaximumHeight);
        var before = connection.Writer.Written.Length;

        constraints.Resend(toplevel, surface);
        var written = connection.Writer.Written.ToArray();
        var resent = written.AsMemory(before);

        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(resent.Span.Slice(WordBytes)) & OpcodeMask).IsEqualTo(SetMinSizeOpcode);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(resent.Span.Slice(HeaderBytes))).IsEqualTo(MinimumWidth);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(resent.Span.Slice(HeaderBytes + WordBytes))).IsEqualTo(MinimumHeight);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(resent.Span.Slice(SizeRequestBytes + WordBytes)) & OpcodeMask).IsEqualTo(SetMaxSizeOpcode);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(resent.Span.Slice(SizeRequestBytes + HeaderBytes))).IsEqualTo(MaximumWidth);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(resent.Span.Slice(SizeRequestBytes + HeaderBytes + WordBytes))).IsEqualTo(MaximumHeight);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(resent.Span.Slice((TwoArguments * SizeRequestBytes) + WordBytes)) & OpcodeMask).IsEqualTo(CommitOpcode);
    }

    /// <summary>The resize request carries the seat, the serial of the press and the edge.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResizeCarriesTheSeatTheSerialAndTheEdge()
    {
        using var connection = NewConnection();
        var toplevel = new XdgToplevel(connection);
        var seat = new WlSeat(connection);

        toplevel.Resize(seat, ResizeSerial, BottomRightEdge);
        var request = connection.Writer.Written.ToArray();

        await Assert.That(request.Length).IsEqualTo(HeaderBytes + (ThreeArguments * WordBytes));
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(ResizeOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes))).IsEqualTo(seat.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(ResizeSerial);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes + (TwoArguments * WordBytes)))).IsEqualTo(BottomRightEdge);
    }

    /// <summary>Creates a connection that records requests without a compositor.</summary>
    /// <returns>The connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
}
