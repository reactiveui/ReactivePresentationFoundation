// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks xdg_toplevel request encoding.</summary>
public sealed class XdgToplevelTests
{
    /// <summary>The size of a request with two integer arguments.</summary>
    private const int SizeRequestBytes = 16;

    /// <summary>The bit position of the message size in the header word.</summary>
    private const int SizeShift = 16;

    /// <summary>The opcode of the maximum-size request.</summary>
    private const uint SetMaxSizeOpcode = 7;

    /// <summary>The opcode of the minimum-size request.</summary>
    private const uint SetMinSizeOpcode = 8;

    /// <summary>The offset of the size and opcode header word.</summary>
    private const int HeaderWordOffset = sizeof(uint);

    /// <summary>The offset of the width argument.</summary>
    private const int WidthOffset = 2 * sizeof(uint);

    /// <summary>The offset of the height argument.</summary>
    private const int HeightOffset = 3 * sizeof(uint);

    /// <summary>The offset of the state array length in a configure event.</summary>
    private const int StateLengthOffset = 2 * sizeof(uint);

    /// <summary>The offset of the first state value in a configure event.</summary>
    private const int StateValueOffset = 3 * sizeof(uint);

    /// <summary>Minimum size requests contain the requested dimensions and opcode.</summary>
    /// <param name="width">The minimum width.</param>
    /// <param name="height">The minimum height.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(320, 240)]
    [Arguments(0, 0)]
    public async Task SetMinSizeWritesRequest(int width, int height)
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var toplevel = new XdgToplevel(connection);
        toplevel.SetMinSize(width, height);

        await AssertSizeRequest(connection.Writer.Written.ToArray(), toplevel.Id, SetMinSizeOpcode, width, height);
    }

    /// <summary>Maximum size requests contain the requested dimensions and opcode.</summary>
    /// <param name="width">The maximum width.</param>
    /// <param name="height">The maximum height.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(1920, 1080)]
    [Arguments(0, 0)]
    public async Task SetMaxSizeWritesRequest(int width, int height)
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var toplevel = new XdgToplevel(connection);
        toplevel.SetMaxSize(width, height);

        await AssertSizeRequest(connection.Writer.Written.ToArray(), toplevel.Id, SetMaxSizeOpcode, width, height);
    }

    /// <summary>Maximized and fullscreen configurations remain under compositor size control.</summary>
    /// <param name="state">The protocol state value.</param>
    /// <param name="expected">Whether the compositor controls the size.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(1U, true)]
    [Arguments(2U, true)]
    [Arguments(4U, false)]
    public async Task ConfigureRecognizesCompositorSizedStates(uint state, bool expected)
    {
        await Assert.That(DispatchConfigure(state)).IsEqualTo(expected);
    }

    /// <summary>Delivers one configure event containing the requested state.</summary>
    /// <param name="state">The protocol state value.</param>
    /// <returns>Whether the compositor controls the size.</returns>
    private static bool DispatchConfigure(uint state)
    {
        using var connection = new WaylandConnection(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
        var toplevel = new XdgToplevel(connection);
        var compositorSized = false;
        toplevel.Configured = (_, _, _, sized) => compositorSized = sized;
        Span<byte> body = stackalloc byte[StateValueOffset + sizeof(uint)];
        body.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(body[StateLengthOffset..], sizeof(uint));
        BinaryPrimitives.WriteUInt32LittleEndian(body[StateValueOffset..], state);
        var reader = new WireReader(body);
        toplevel.Dispatch(0, ref reader);
        return compositorSized;
    }

    /// <summary>Checks the full request header and arguments.</summary>
    /// <param name="request">The encoded request.</param>
    /// <param name="objectId">The target object id.</param>
    /// <param name="opcode">The request opcode.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task AssertSizeRequest(byte[] request, uint objectId, uint opcode, int width, int height)
    {
        await Assert.That(request.Length).IsEqualTo(SizeRequestBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request)).IsEqualTo(objectId);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderWordOffset))).IsEqualTo(((uint)SizeRequestBytes << SizeShift) | opcode);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(request.AsSpan(WidthOffset))).IsEqualTo(width);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(request.AsSpan(HeightOffset))).IsEqualTo(height);
    }
}
