// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;

namespace RPF.Wayland.Tests;

/// <summary>Checks size-limit translation and the atomic surface commit.</summary>
public sealed class WaylandSizeConstraintsTests
{
    /// <summary>Size of a message header.</summary>
    private const int HeaderSize = 8;

    /// <summary>Size of an integer argument.</summary>
    private const int IntSize = sizeof(int);

    /// <summary>Number of integer dimensions in each size request.</summary>
    private const int Dimensions = 2;

    /// <summary>Size of a size request.</summary>
    private const int SizeRequestBytes = HeaderSize + (Dimensions * IntSize);

    /// <summary>Size of both requests and the commit.</summary>
    private const int BatchBytes = (Dimensions * SizeRequestBytes) + HeaderSize;

    /// <summary>Offset of the request opcode.</summary>
    private const int OpcodeOffset = sizeof(uint);

    /// <summary>The minimum size request opcode.</summary>
    private const ushort MinOpcode = 8;

    /// <summary>The maximum size request opcode.</summary>
    private const ushort MaxOpcode = 7;

    /// <summary>The surface commit request opcode.</summary>
    private const ushort CommitOpcode = 6;

    /// <summary>A fractional minimum width.</summary>
    private const double FractionalMinimum = 10.2;

    /// <summary>Another minimum that rounds to the same width.</summary>
    private const double OtherMinimum = 10.1;

    /// <summary>A third minimum that rounds to the same width.</summary>
    private const double RepeatedMinimum = 10.9;

    /// <summary>The rounded minimum width.</summary>
    private const int RoundedMinWidth = 11;

    /// <summary>The test minimum height.</summary>
    private const int MinHeight = 20;

    /// <summary>A fractional maximum width.</summary>
    private const double FractionalMaximum = 100.9;

    /// <summary>The rounded maximum width.</summary>
    private const int RoundedMaxWidth = 100;

    /// <summary>A maximum width used before reset.</summary>
    private const int ResetMaxWidth = 200;

    /// <summary>A fractional offset within the same integer.</summary>
    private const double FractionOne = 0.8;

    /// <summary>Another fractional offset within the same integer.</summary>
    private const double FractionTwo = 0.1;

    /// <summary>The test maximum height.</summary>
    private const int MaxHeight = 300;

    /// <summary>Limits are rounded in logical units and applied by a single surface commit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApplyCommitsBothRoundedLimitsTogether()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var toplevel = new XdgToplevel(connection);
        var surface = new WlSurface(connection);
        var constraints = new WaylandSizeConstraints();

        var sent = constraints.Apply(toplevel, surface, FractionalMinimum, MinHeight, FractionalMaximum, double.PositiveInfinity);
        var bytes = connection.Writer.Written.ToArray();

        await Assert.That(sent).IsTrue();
        await Assert.That(constraints.ConstrainWidth(0)).IsEqualTo(RoundedMinWidth);
        await Assert.That(constraints.ConstrainWidth(ResetMaxWidth)).IsEqualTo(RoundedMaxWidth);
        await Assert.That(constraints.ConstrainHeight(0)).IsEqualTo(MinHeight);
        await Assert.That(constraints.ConstrainHeight(MaxHeight)).IsEqualTo(MaxHeight);
        await Assert.That(bytes.Length).IsEqualTo(BatchBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(bytes)).IsEqualTo(toplevel.Id);
        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(OpcodeOffset))).IsEqualTo(MinOpcode);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(HeaderSize))).IsEqualTo(RoundedMinWidth);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(HeaderSize + IntSize))).IsEqualTo(MinHeight);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(SizeRequestBytes))).IsEqualTo(toplevel.Id);
        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(SizeRequestBytes + OpcodeOffset))).IsEqualTo(MaxOpcode);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(SizeRequestBytes + HeaderSize))).IsEqualTo(RoundedMaxWidth);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(SizeRequestBytes + HeaderSize + IntSize))).IsEqualTo(0);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(Dimensions * SizeRequestBytes))).IsEqualTo(surface.Id);
        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan((Dimensions * SizeRequestBytes) + OpcodeOffset))).IsEqualTo(CommitOpcode);
    }

    /// <summary>Equivalent limits are not committed twice; subsequent resets clear both limits.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApplyRepeatedAndResetLimitsOnlyCommitsChanges()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var toplevel = new XdgToplevel(connection);
        var surface = new WlSurface(connection);
        var constraints = new WaylandSizeConstraints();

        _ = constraints.Apply(toplevel, surface, OtherMinimum, 0, ResetMaxWidth + FractionOne, MaxHeight);
        var repeated = constraints.Apply(toplevel, surface, RepeatedMinimum, 0, ResetMaxWidth + FractionTwo, MaxHeight);
        var reset = constraints.Apply(toplevel, surface, 0, 0, double.PositiveInfinity, double.PositiveInfinity);
        var bytes = connection.Writer.Written.ToArray();

        await Assert.That(repeated).IsFalse();
        await Assert.That(reset).IsTrue();
        await Assert.That(bytes.Length).IsEqualTo(Dimensions * BatchBytes);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(BatchBytes + HeaderSize))).IsEqualTo(0);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(BatchBytes + HeaderSize + IntSize))).IsEqualTo(0);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(BatchBytes + SizeRequestBytes + HeaderSize))).IsEqualTo(0);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(BatchBytes + SizeRequestBytes + HeaderSize + IntSize))).IsEqualTo(0);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(BatchBytes + (Dimensions * SizeRequestBytes)))).IsEqualTo(surface.Id);
    }

    /// <summary>A fractional range too narrow for an integer remains valid for the protocol.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApplyUnrepresentableRangeUsesMinimumAsMaximum()
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var toplevel = new XdgToplevel(connection);
        var surface = new WlSurface(connection);
        var constraints = new WaylandSizeConstraints();

        _ = constraints.Apply(toplevel, surface, OtherMinimum, 0, FractionalMinimum, 0);
        var bytes = connection.Writer.Written.ToArray();

        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(HeaderSize))).IsEqualTo(RoundedMinWidth);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(SizeRequestBytes + HeaderSize))).IsEqualTo(RoundedMinWidth);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(SizeRequestBytes + HeaderSize + IntSize))).IsEqualTo(1);
    }
}
