// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Verifies legacy wheel wire decoding without requiring a compositor.</summary>
public sealed class PointerDiscreteWheelTests
{
    /// <summary>Legacy wheel steps use the host detent units and preserve their axis and sign.</summary>
    /// <param name="axis">The scroll axis.</param>
    /// <param name="steps">The signed step count.</param>
    /// <param name="released">Whether the pointer has been retired.</param>
    /// <param name="subscribed">Whether a consumer has subscribed to wheel input.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0U, 1, false, true)]
    [Arguments(1U, -2, false, true)]
    [Arguments(0U, 1, true, true)]
    [Arguments(0U, 1, false, false)]
    public async Task DecodesDiscreteWheel(uint axis, int steps, bool released, bool subscribed)
    {
        const int discreteEvent = 8;
        const int detent = 120;
        const uint versionBeforeRelease = 2;
        using var connection = new WaylandConnection(new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified));
        var pointer = new WlPointer(connection);
        var calls = 0;
        uint receivedAxis = 0;
        var receivedDelta = 0;
        pointer.WheelScrolled = (valueAxis, valueDelta) =>
        {
            calls++;
            receivedAxis = valueAxis;
            receivedDelta = valueDelta;
        };
        if (!subscribed)
        {
            pointer.WheelScrolled = null;
        }

        if (released)
        {
            pointer.Release(versionBeforeRelease);
        }

        Dispatch(pointer, axis, steps, discreteEvent);
        await Assert.That(calls).IsEqualTo(released || !subscribed ? 0 : 1);
        if (released || !subscribed)
        {
            return;
        }

        await Assert.That(receivedAxis).IsEqualTo(axis);
        await Assert.That(receivedDelta).IsEqualTo(steps * detent);
    }

    /// <summary>Dispatches the two-word axis_discrete payload outside an asynchronous method.</summary>
    /// <param name="pointer">The target pointer.</param>
    /// <param name="axis">The scroll axis.</param>
    /// <param name="steps">The signed step count.</param>
    /// <param name="opcode">The wire event opcode.</param>
    private static void Dispatch(WlPointer pointer, uint axis, int steps, int opcode)
    {
        var bytes = new byte[sizeof(uint) + sizeof(int)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, axis);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(sizeof(uint)), steps);
        var reader = new WireReader(bytes);
        pointer.Dispatch(opcode, ref reader);
    }
}
