// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using System.Reflection;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks seat retirement and queued capability events.</summary>
public sealed class SeatRetirementTests
{
    /// <summary>The size of a Wayland message header.</summary>
    private const uint HeaderBytes = 8;

    /// <summary>The number of bits before the size in a header word.</summary>
    private const int SizeShift = 16;

    /// <summary>A later version used to verify release remains idempotent.</summary>
    private const uint LaterVersion = 9;

    /// <summary>The wl_seat release opcode.</summary>
    private const uint ReleaseOpcode = 3;

    /// <summary>Checks the versioned destructor and object registration lifetime.</summary>
    /// <param name="version">The bound seat version.</param>
    /// <param name="expectedLength">The expected length of the release request.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(1U, 0)]
    [Arguments(4U, 0)]
    [Arguments(5U, 8)]
    [Arguments(9U, 8)]
    public async Task ReleaseSendsDestructorOnceAndWaitsForDeleteId(uint version, int expectedLength)
    {
        using var connection = NewConnection();
        var seat = connection.Add(new WlSeat(connection));
        seat.Release(version);
        seat.Release(LaterVersion);
        var requests = connection.Writer.Written.ToArray();
        await Assert.That(requests.Length).IsEqualTo(expectedLength);
        if (expectedLength > 0)
        {
            await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(requests)).IsEqualTo(seat.Id);
            await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(requests.AsSpan(sizeof(uint)))).IsEqualTo((HeaderBytes << SizeShift) | ReleaseOpcode);
        }

        var objects = (Dictionary<uint, WaylandObject>)typeof(WaylandConnection)
            .GetField("_objects", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(connection)!;
        await Assert.That(objects.ContainsKey(seat.Id)).IsTrue();
        DeleteId(connection.Display, seat.Id);
        await Assert.That(objects.ContainsKey(seat.Id)).IsFalse();
    }

    /// <summary>Capability callbacks stop on retirement, including callbacks assigned afterwards.</summary>
    /// <param name="version">The bound seat version.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(4U)]
    [Arguments(5U)]
    public async Task QueuedCapabilitiesAreIgnoredAfterRelease(uint version)
    {
        using var connection = NewConnection();
        var seat = new WlSeat(connection);
        var calls = 0;
        seat.CapabilitiesChanged = _ => calls++;
        DispatchCapabilities(seat);
        await Assert.That(calls).IsEqualTo(1);
        seat.Release(version);
        await Assert.That(seat.CapabilitiesChanged is null).IsTrue();
        seat.CapabilitiesChanged = _ => calls++;
        DispatchCapabilities(seat);
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Creates a connection without a compositor for direct protocol testing.</summary>
    /// <returns>The connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>Delivers a capability event to the seat.</summary>
    /// <param name="seat">The receiving seat.</param>
    private static void DispatchCapabilities(WlSeat seat)
    {
        var reader = new WireReader(new byte[sizeof(uint)]);
        seat.Dispatch(0, ref reader);
    }

    /// <summary>Delivers the compositor's delete_id event.</summary>
    /// <param name="display">The receiving display.</param>
    /// <param name="id">The object id.</param>
    private static void DeleteId(WlDisplay display, uint id)
    {
        Span<byte> data = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(data, id);
        var reader = new WireReader(data);
        display.Dispatch(1, ref reader);
    }
}
