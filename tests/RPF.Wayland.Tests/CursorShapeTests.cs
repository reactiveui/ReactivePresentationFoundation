// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks the wire encoding of the cursor requests: the cursor-shape-v1 requests and wl_pointer.set_cursor.</summary>
public sealed class CursorShapeTests
{
    /// <summary>The byte size of a protocol word.</summary>
    private const int WordBytes = sizeof(uint);

    /// <summary>The byte size of a protocol header.</summary>
    private const int HeaderBytes = 2 * WordBytes;

    /// <summary>The shift of the message size in the header.</summary>
    private const int SizeShift = 16;

    /// <summary>The mask of the opcode in the header.</summary>
    private const uint OpcodeMask = 0xFFFF;

    /// <summary>The serial that the checks use.</summary>
    private const uint Serial = 42;

    /// <summary>The shape number of the text cursor.</summary>
    private const uint TextShape = 9;

    /// <summary>The button event opcode.</summary>
    private const int ButtonEvent = 3;

    /// <summary>The serial of a later button event.</summary>
    private const uint ButtonSerial = 77;

    /// <summary>The number of words of a request with two arguments.</summary>
    private const int TwoArguments = 2;

    /// <summary>The number of words of a request with four arguments.</summary>
    private const int FourArguments = 4;

    /// <summary>The index of the third word of an event.</summary>
    private const int ThirdWord = 2;

    /// <summary>The index of the fourth word of an event.</summary>
    private const int FourthWord = 3;

    /// <summary>The shape number of the default cursor.</summary>
    private const uint DefaultShape = 1;

    /// <summary>The shape number of the east-west resize cursor.</summary>
    private const uint EastWestShape = 26;

    /// <summary>The shape number of the all-scroll cursor.</summary>
    private const uint AllScrollShape = 32;

    /// <summary>The surface id used by the checks.</summary>
    private const uint Surface = 5;

    /// <summary>The get_pointer request carries the new device id and the pointer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ManagerRequestsTheShapeDeviceOfThePointer()
    {
        using var connection = NewConnection();
        var manager = new WpCursorShapeManagerV1(connection);
        var pointer = new WlPointer(connection);

        var device = manager.GetPointer(pointer);
        var request = connection.Writer.Written.ToArray();

        await Assert.That(request.Length).IsEqualTo(HeaderBytes + (TwoArguments * WordBytes));
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request)).IsEqualTo(manager.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(1U);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes))).IsEqualTo(device.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(pointer.Id);
    }

    /// <summary>The set_shape request carries the enter serial and the shape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeviceSetsTheShapeWithTheSerial()
    {
        using var connection = NewConnection();
        var device = new WpCursorShapeDeviceV1(connection);

        device.SetShape(Serial, TextShape);
        var request = connection.Writer.Written.ToArray();

        await Assert.That(request.Length).IsEqualTo(HeaderBytes + (TwoArguments * WordBytes));
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(1U);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes))).IsEqualTo(Serial);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(TextShape);
    }

    /// <summary>The set_cursor request with no surface hides the cursor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointerHidesTheCursorWithoutASurface()
    {
        using var connection = NewConnection();
        var pointer = new WlPointer(connection);

        pointer.SetCursor(Serial, 0, 0, 0);
        var request = connection.Writer.Written.ToArray();

        await Assert.That(request.Length).IsEqualTo(HeaderBytes + (FourArguments * WordBytes));
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(0U);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes))).IsEqualTo(Serial);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(0U);
    }

    /// <summary>The pointer keeps the serial of the enter event after a button event changed the input serial.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointerKeepsTheEnterSerial()
    {
        using var connection = NewConnection();
        var pointer = new WlPointer(connection);

        Dispatch(pointer, 0, Serial, Surface, 0, 0);
        Dispatch(pointer, ButtonEvent, ButtonSerial, 0, 1, 1);

        await Assert.That(pointer.EnterSerial).IsEqualTo(Serial);
        await Assert.That(connection.InputSerial).IsEqualTo(ButtonSerial);
    }

    /// <summary>The shape numbers are those of the protocol.</summary>
    /// <param name="expected">The number of the protocol.</param>
    /// <param name="actual">The number the client uses.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(DefaultShape, CursorShapes.Default)]
    [Arguments(TextShape, CursorShapes.Text)]
    [Arguments(EastWestShape, CursorShapes.EastWestResize)]
    [Arguments(AllScrollShape, CursorShapes.AllScroll)]
    public async Task ShapeNumbersMatchTheProtocol(uint expected, uint actual) => await Assert.That(actual).IsEqualTo(expected);

    /// <summary>Creates a connection that records requests without a compositor.</summary>
    /// <returns>The connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>Delivers an event of the pointer that starts with a serial, such as enter and button.</summary>
    /// <param name="pointer">The pointer.</param>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="serial">The serial.</param>
    /// <param name="second">The second word: the surface for enter, the time for a button.</param>
    /// <param name="third">The third word: the x position for enter, the button for a button.</param>
    /// <param name="fourth">The fourth word: the y position for enter, the state for a button.</param>
    private static void Dispatch(WlPointer pointer, int opcode, uint serial, uint second, int third, int fourth)
    {
        var bytes = new byte[FourArguments * WordBytes];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, serial);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(WordBytes), second);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(TwoArguments * WordBytes), third);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(FourthWord * WordBytes), fourth);
        var reader = new WireReader(bytes);
        pointer.Dispatch(opcode, ref reader);
    }
}
