// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks the xdg_toplevel requests that change the window state and the maximized state of its configure event.</summary>
public sealed class ToplevelStateTests
{
    /// <summary>The byte size of a protocol word.</summary>
    private const int WordBytes = sizeof(uint);

    /// <summary>The byte size of a protocol header.</summary>
    private const int HeaderBytes = 2 * WordBytes;

    /// <summary>The mask of the opcode in the header.</summary>
    private const uint OpcodeMask = 0xFFFF;

    /// <summary>The number of requests the state check writes.</summary>
    private const int ThreeRequests = 3;

    /// <summary>The index of the third request.</summary>
    private const int SecondRequest = 2;

    /// <summary>The index of the first state in a configure body.</summary>
    private const int StatesStart = 3;

    /// <summary>The index of the length of the states array in a configure body.</summary>
    private const int StatesLength = 2;

    /// <summary>The serial of the pointer press.</summary>
    private const uint Serial = 31;

    /// <summary>The move request opcode.</summary>
    private const uint MoveOpcode = 5;

    /// <summary>The set_maximized request opcode.</summary>
    private const uint SetMaximizedOpcode = 9;

    /// <summary>The unset_maximized request opcode.</summary>
    private const uint UnsetMaximizedOpcode = 10;

    /// <summary>The set_minimized request opcode.</summary>
    private const uint SetMinimizedOpcode = 13;

    /// <summary>The configure event opcode.</summary>
    private const int ConfigureEvent = 0;

    /// <summary>The xdg_toplevel state number of maximized.</summary>
    private const uint MaximizedState = 1;

    /// <summary>The xdg_toplevel state number of activated.</summary>
    private const uint ActivatedState = 4;

    /// <summary>The state requests carry no arguments and use the opcodes of the protocol.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StateRequestsUseTheirOpcodes()
    {
        using var connection = NewConnection();
        var toplevel = new XdgToplevel(connection);

        toplevel.SetMaximized();
        toplevel.UnsetMaximized();
        toplevel.SetMinimized();
        var written = connection.Writer.Written.ToArray();

        await Assert.That(written.Length).IsEqualTo(ThreeRequests * HeaderBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(SetMaximizedOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(HeaderBytes + WordBytes)) & OpcodeMask).IsEqualTo(UnsetMaximizedOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan((SecondRequest * HeaderBytes) + WordBytes)) & OpcodeMask).IsEqualTo(SetMinimizedOpcode);
    }

    /// <summary>The move request carries the seat and the serial of the press.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MoveCarriesTheSeatAndTheSerial()
    {
        using var connection = NewConnection();
        var toplevel = new XdgToplevel(connection);
        var seat = new WlSeat(connection);

        toplevel.Move(seat, Serial);
        var written = connection.Writer.Written.ToArray();

        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(MoveOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(HeaderBytes))).IsEqualTo(seat.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(Serial);
    }

    /// <summary>A configure event reports whether the maximized state is present.</summary>
    /// <param name="maximized">Whether the event lists the maximized state.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ConfigureReportsTheMaximizedState(bool maximized)
    {
        using var connection = NewConnection();
        var toplevel = new XdgToplevel(connection);
        bool? reported = null;
        toplevel.MaximizedChanged = value => reported = value;
        var states = maximized ? new[] { ActivatedState, MaximizedState } : [ActivatedState];
        var bytes = new byte[(StatesStart * WordBytes) + (states.Length * WordBytes)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(StatesLength * WordBytes), (uint)(states.Length * WordBytes));
        for (var index = 0; index < states.Length; index++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan((StatesStart + index) * WordBytes), states[index]);
        }

        var reader = new WireReader(bytes);
        toplevel.Dispatch(ConfigureEvent, ref reader);

        await Assert.That(reported).IsEqualTo(maximized);
    }

    /// <summary>Creates a connection that records requests without a compositor.</summary>
    /// <returns>The connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));
}
