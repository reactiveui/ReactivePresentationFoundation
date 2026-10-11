// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Reflection;
using RPF.Wayland.Interop;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks the lifetime of retired seat devices and queued input events.</summary>
public sealed class SeatDeviceRetirementTests
{
    /// <summary>Size of a request header.</summary>
    private const int HeaderBytes = 8;

    /// <summary>Shift of the size in a message header.</summary>
    private const int SizeShift = 16;

    /// <summary>A seat version supporting the release request.</summary>
    private const uint ReleaseVersion = 3;

    /// <summary>A later seat version.</summary>
    private const uint LaterVersion = 9;

    /// <summary>The final common keyboard and pointer event opcode.</summary>
    private const int LastCommonEvent = 5;

    /// <summary>The pointer high-resolution scroll event opcode.</summary>
    private const int WheelEvent = 9;

    /// <summary>Checks the version-dependent destructor requests and repeated retirement.</summary>
    /// <param name="version">The bound seat version.</param>
    /// <param name="expectedLength">The expected request bytes.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(1U, 0)]
    [Arguments(2U, 0)]
    [Arguments(3U, 16)]
    [Arguments(9U, 16)]
    public async Task ReleaseSendsVersionedDestructorsOnlyOnce(uint version, int expectedLength)
    {
        using var connection = NewConnection();
        var keyboard = connection.Add(new WlKeyboard(connection));
        var pointer = connection.Add(new WlPointer(connection));
        keyboard.Release(version);
        pointer.Release(version);
        keyboard.Release(LaterVersion);
        pointer.Release(LaterVersion);
        var requests = connection.Writer.Written.ToArray();
        await Assert.That(requests.Length).IsEqualTo(expectedLength);
        if (expectedLength > 0)
        {
            await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(requests)).IsEqualTo(keyboard.Id);
            await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(requests.AsSpan(sizeof(uint)))).IsEqualTo((uint)HeaderBytes << SizeShift);
            await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(requests.AsSpan(HeaderBytes))).IsEqualTo(pointer.Id);
            await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(requests.AsSpan(HeaderBytes + sizeof(uint)))).IsEqualTo(((uint)HeaderBytes << SizeShift) | 1U);
        }

        var objects = (Dictionary<uint, WaylandObject>)typeof(WaylandConnection)
            .GetField("_objects", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(connection)!;
        await Assert.That(objects.ContainsKey(keyboard.Id)).IsTrue();
        await Assert.That(objects.ContainsKey(pointer.Id)).IsTrue();
        DeleteId(connection.Display, keyboard.Id);
        DeleteId(connection.Display, pointer.Id);
        await Assert.That(objects.ContainsKey(keyboard.Id)).IsFalse();
        await Assert.That(objects.ContainsKey(pointer.Id)).IsFalse();
    }

    /// <summary>Queued input events cannot invoke any handlers or update the input serial after retirement.</summary>
    /// <param name="version">The bound seat version.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(2U)]
    [Arguments(3U)]
    public async Task QueuedInputIsIgnoredAfterRelease(uint version)
    {
        using var connection = NewConnection();
        var keyboard = new WlKeyboard(connection);
        var pointer = new WlPointer(connection);
        var calls = 0;
        keyboard.Release(version);
        pointer.Release(version);
        keyboard.Entered = _ => calls++;
        keyboard.Left = _ => calls++;
        keyboard.KeyChanged = (_, _) => calls++;
        keyboard.ModifiersChanged = (_, _, _, _) => calls++;
        keyboard.RepeatInfoChanged = (_, _) => calls++;
        pointer.Entered = (_, _, _) => calls++;
        pointer.Left = _ => calls++;
        pointer.Moved = (_, _) => calls++;
        pointer.ButtonChanged = (_, _) => calls++;
        pointer.Scrolled = (_, _) => calls++;
        pointer.WheelScrolled = (_, _) => calls++;
        pointer.FrameEnded = () => calls++;
        for (var opcode = 1; opcode <= LastCommonEvent; opcode++)
        {
            Dispatch(keyboard, opcode);
        }

        for (var opcode = 0; opcode <= LastCommonEvent; opcode++)
        {
            Dispatch(pointer, opcode);
        }

        Dispatch(pointer, WheelEvent);
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(connection.InputSerial).IsEqualTo(0U);
    }

    /// <summary>A retired keyboard consumes and closes the descriptor of an already queued keymap.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task QueuedKeymapClosesItsDescriptor()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var connection = NewConnection();
        var keyboard = new WlKeyboard(connection);
        var calls = 0;
        keyboard.Release(ReleaseVersion);
        keyboard.KeymapReceived = (_, _) => calls++;
        var result = DispatchKeymapWithPipe(connection, keyboard);
        await Assert.That(result.QueueCount).IsEqualTo(0);
        await Assert.That(result.Hangup).IsTrue();
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Creates a connection without a compositor for direct protocol testing.</summary>
    /// <returns>The connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>Delivers a zero-filled event body to a device.</summary>
    /// <param name="target">The device receiving the event.</param>
    /// <param name="opcode">The event opcode.</param>
    private static void Dispatch(WaylandObject target, int opcode)
    {
        var reader = new WireReader(new byte[24]);
        target.Dispatch(opcode, ref reader);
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

    /// <summary>Queues a pipe descriptor, delivers the event and observes the peer's hangup.</summary>
    /// <param name="connection">The owning connection.</param>
    /// <param name="keyboard">The receiving keyboard.</param>
    /// <returns>The remaining descriptor count and whether its peer was closed.</returns>
    private static unsafe (int QueueCount, bool Hangup) DispatchKeymapWithPipe(WaylandConnection connection, WlKeyboard keyboard)
    {
        var ends = stackalloc int[2];
        if (LibC.CreatePipe(ends, LibC.CloseOnExec) != 0)
        {
            throw new InvalidOperationException("Could not create a pipe for the queued keymap.");
        }

        var descriptors = (Queue<int>)typeof(WaylandConnection)
            .GetField("_descriptors", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(connection)!;
        descriptors.Enqueue(ends[1]);
        try
        {
            Dispatch(keyboard, 0);
            var poll = new PollDescriptor { Descriptor = ends[0], Events = LibC.PollIn };
            _ = LibC.Poll(&poll, 1, 0);
            return (descriptors.Count, (poll.ReturnedEvents & 0x10) != 0);
        }
        finally
        {
            _ = LibC.Close(ends[0]);
        }
    }
}
