// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Input;
using RPF.Platform.Windows;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Tests;

/// <summary>Verifies that the WM_POINTER messages of pens and touch contacts decode into host packets, with recorded message sequences and a fake reader of the pointer information.</summary>
public sealed class WindowsPointerMessageDecoderTests
{
    /// <summary>The identifier of the pen pointer.</summary>
    private const uint PenId = 5;

    /// <summary>The identifier of the first touch pointer.</summary>
    private const uint TouchId = 9;

    /// <summary>The PT_MOUSE pointer type.</summary>
    private const uint MouseType = 4;

    /// <summary>The offset of the client area from the screen origin in pixels.</summary>
    private const int ClientOffset = 100;

    /// <summary>The horizontal screen position of the pointer.</summary>
    private const int ScreenX = 130;

    /// <summary>The vertical screen position of the pointer.</summary>
    private const int ScreenY = 140;

    /// <summary>The pressure value that is half of the highest.</summary>
    private const uint HalfPressure = 512;

    /// <summary>The tilt of the pen along x in degrees.</summary>
    private const int TiltX = -25;

    /// <summary>The tilt of the pen along y in degrees.</summary>
    private const int TiltY = 40;

    /// <summary>The number of packets of a stroke that is entered, pressed, moved, released and left.</summary>
    private const int StrokePackets = 5;

    /// <summary>The normalized pressure of half of the highest pressure.</summary>
    private const float HalfPressureValue = 0.5F;

    /// <summary>The number of packets of a touch contact that is pressed, moved and released.</summary>
    private const int TouchPackets = 3;

    /// <summary>The tolerance of a pressure comparison.</summary>
    private const float Tolerance = 0.001F;

    /// <summary>The contact area of the touch in screen pixels: 30 wide and 50 high.</summary>
    private static readonly NativeRect ContactArea = new() { Left = 100, Top = 200, Right = 130, Bottom = 250 };

    /// <summary>A pen stroke becomes a proximity entry, a press, a move, a release and a proximity exit, with the client position, the normalized pressure, the tilt and the pen state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APenStrokeDecodesInOrder()
    {
        var decoder = new PointerMessageDecoder();
        var reader = new FakeReader();
        reader.SetPen(PenId, PointerMessageDecoder.InRangeFlag, 0);
        var entered = decoder.Handle(Win32.WmPointerEnter, PenId, reader);
        reader.SetPen(PenId, PointerMessageDecoder.InRangeFlag | PointerMessageDecoder.InContactFlag, HalfPressure);
        _ = decoder.Handle(Win32.WmPointerDown, PenId, reader);
        reader.SetPen(PenId, PointerMessageDecoder.InRangeFlag | PointerMessageDecoder.InContactFlag, HalfPressure, PointerMessageDecoder.PenBarrelFlag | PointerMessageDecoder.PenEraserFlag);
        _ = decoder.Handle(Win32.WmPointerUpdate, PenId, reader);
        reader.SetPen(PenId, PointerMessageDecoder.InRangeFlag, 0);
        _ = decoder.Handle(Win32.WmPointerUp, PenId, reader);
        _ = decoder.Handle(Win32.WmPointerLeave, PenId, reader);
        var packets = Drain(decoder);

        await Assert.That(entered).IsTrue();
        await Assert.That(packets.Count).IsEqualTo(StrokePackets);
        await Assert.That(packets[0].Kind).IsEqualTo(InputPacket.PointerProximityEntered);
        await Assert.That(packets[1].Kind).IsEqualTo(InputPacket.PointerPressed);
        await Assert.That(packets[1].Button).IsEqualTo(1U);
        await Assert.That(packets[1].Pressure).IsEqualTo(HalfPressureValue).Within(Tolerance);
        await Assert.That(packets[2].Kind).IsEqualTo(InputPacket.PointerMoved);
        await Assert.That(packets[2].PenFlags).IsEqualTo(InputPacket.PenBarrel | InputPacket.PenInverted);
        await Assert.That(packets[3].Kind).IsEqualTo(InputPacket.PointerReleased);
        await Assert.That(packets[3].Pressure).IsEqualTo(0F);
        await Assert.That(packets[4].Kind).IsEqualTo(InputPacket.PointerProximityLeft);
        await Assert.That(packets[0].Device).IsEqualTo(InputPacket.DevicePen);
        await Assert.That(packets[0].PointerId).IsEqualTo(PenId);
        await Assert.That(packets[0].X).IsEqualTo(ScreenX - ClientOffset);
        await Assert.That(packets[0].Y).IsEqualTo(ScreenY - ClientOffset);
        await Assert.That(packets[2].TiltX).IsEqualTo(TiltX);
        await Assert.That(packets[2].TiltY).IsEqualTo(TiltY);
    }

    /// <summary>A touch contact decodes into a press, moves while it is down, and a release; a move while it is not down adds nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATouchContactDecodesPressMoveRelease()
    {
        var decoder = new PointerMessageDecoder();
        var reader = new FakeReader();
        reader.SetTouch(TouchId, PointerMessageDecoder.InRangeFlag);
        _ = decoder.Handle(Win32.WmPointerUpdate, TouchId, reader);
        reader.SetTouch(TouchId, PointerMessageDecoder.InRangeFlag | PointerMessageDecoder.InContactFlag);
        _ = decoder.Handle(Win32.WmPointerDown, TouchId, reader);
        _ = decoder.Handle(Win32.WmPointerUpdate, TouchId, reader);
        _ = decoder.Handle(Win32.WmPointerUp, TouchId, reader);
        var packets = Drain(decoder);

        await Assert.That(packets.Count).IsEqualTo(TouchPackets);
        await Assert.That(packets[0].Kind).IsEqualTo(InputPacket.PointerPressed);
        await Assert.That(packets[1].Kind).IsEqualTo(InputPacket.PointerMoved);
        await Assert.That(packets[2].Kind).IsEqualTo(InputPacket.PointerReleased);
        await Assert.That(packets[0].Device).IsEqualTo(InputPacket.DeviceTouch);
        await Assert.That(packets[0].PointerId).IsEqualTo(TouchId);
        await Assert.That(packets[0].Pressure).IsEqualTo(1F);
    }

    /// <summary>A lost capture or a cancelled flag cancels a contact that is down, and a contact that is not down is not cancelled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureLossAndCancelFlagsCancelContacts()
    {
        var decoder = new PointerMessageDecoder();
        var reader = new FakeReader();
        reader.SetTouch(TouchId, PointerMessageDecoder.InRangeFlag | PointerMessageDecoder.InContactFlag);
        _ = decoder.Handle(Win32.WmPointerDown, TouchId, reader);
        _ = decoder.Handle(Win32.WmPointerCaptureChanged, TouchId, reader);
        _ = decoder.Handle(Win32.WmPointerCaptureChanged, TouchId, reader);
        reader.SetPen(PenId, PointerMessageDecoder.InContactFlag, 0);
        _ = decoder.Handle(Win32.WmPointerDown, PenId, reader);
        reader.SetPen(PenId, PointerMessageDecoder.InContactFlag | PointerMessageDecoder.CanceledFlag, 0);
        _ = decoder.Handle(Win32.WmPointerUpdate, PenId, reader);
        var packets = Drain(decoder);

        await Assert.That(packets.Count).IsEqualTo(StrokePackets - 1);
        await Assert.That(packets[1].Kind).IsEqualTo(InputPacket.PointerCanceled);
        await Assert.That(packets[3].Kind).IsEqualTo(InputPacket.PointerCanceled);
    }

    /// <summary>Mouse pointers and unknown pointers are not handled, so the default procedure keeps them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MouseAndUnknownPointersAreNotHandled()
    {
        var decoder = new PointerMessageDecoder();
        var reader = new FakeReader();
        reader.Types[PenId] = MouseType;

        var mouse = decoder.Handle(Win32.WmPointerDown, PenId, reader);
        var unknown = decoder.Handle(Win32.WmPointerDown, TouchId, reader);

        await Assert.That(mouse).IsFalse();
        await Assert.That(unknown).IsFalse();
        await Assert.That(decoder.TryDequeue(out _)).IsFalse();
    }

    /// <summary>A touch that reports its contact area carries the width and height of the area, and one that does not carries none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATouchCarriesItsContactArea()
    {
        var decoder = new PointerMessageDecoder();
        var reader = new FakeReader();
        reader.SetTouchArea(TouchId, PointerMessageDecoder.InContactFlag, ContactArea, PointerMessageDecoder.TouchContactAreaMask);
        _ = decoder.Handle(Win32.WmPointerDown, TouchId, reader);
        reader.SetTouchArea(TouchId, PointerMessageDecoder.InContactFlag, ContactArea, 0);
        _ = decoder.Handle(Win32.WmPointerUpdate, TouchId, reader);
        var packets = Drain(decoder);

        await Assert.That(packets[0].ContactWidth).IsEqualTo(ContactArea.Width);
        await Assert.That(packets[0].ContactHeight).IsEqualTo(ContactArea.Height);
        await Assert.That(packets[1].ContactWidth).IsEqualTo(0F);
        await Assert.That(packets[1].ContactHeight).IsEqualTo(0F);
    }

    /// <summary>The pointer identifier is the low word of the word parameter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePointerIdentifierIsTheLowWord()
    {
        var decoder = new PointerMessageDecoder();
        var reader = new FakeReader();
        reader.SetTouch(TouchId, PointerMessageDecoder.InContactFlag);
        const nuint highWord = 0x1234_0000;

        _ = decoder.Handle(Win32.WmPointerDown, highWord | TouchId, reader);

        await Assert.That(decoder.TryDequeue(out var packet)).IsTrue();
        await Assert.That(packet.PointerId).IsEqualTo(TouchId);
    }

    /// <summary>Takes every decoded packet.</summary>
    /// <param name="decoder">The decoder.</param>
    /// <returns>The packets in order.</returns>
    private static List<InputPacket> Drain(PointerMessageDecoder decoder)
    {
        var packets = new List<InputPacket>();
        while (decoder.TryDequeue(out var packet))
        {
            packets.Add(packet);
        }

        return packets;
    }

    /// <summary>Supplies pointer information that a test sets.</summary>
    private sealed class FakeReader : IPointerInfoReader
    {
        /// <summary>Gets the pointer types by identifier.</summary>
        internal Dictionary<uint, uint> Types { get; } = [];

        /// <summary>Gets the pen states by identifier.</summary>
        private Dictionary<uint, NativePointerPenInfo> Pens { get; } = [];

        /// <summary>Gets the touch states by identifier.</summary>
        private Dictionary<uint, NativePointerTouchInfo> Touches { get; } = [];

        /// <inheritdoc />
        public bool TryReadType(uint pointerId, out uint pointerType) => Types.TryGetValue(pointerId, out pointerType);

        /// <inheritdoc />
        public bool TryReadPen(uint pointerId, out NativePointerPenInfo info) => Pens.TryGetValue(pointerId, out info);

        /// <inheritdoc />
        public bool TryReadTouch(uint pointerId, out NativePointerTouchInfo info) => Touches.TryGetValue(pointerId, out info);

        /// <inheritdoc />
        public bool TryScreenToClient(NativePoint screen, out int x, out int y)
        {
            x = screen.X - ClientOffset;
            y = screen.Y - ClientOffset;
            return true;
        }

        /// <summary>Sets the state of a pen.</summary>
        /// <param name="id">The pointer identifier.</param>
        /// <param name="flags">The pointer flags.</param>
        /// <param name="pressure">The pressure from 0 to 1024.</param>
        /// <param name="penFlags">The pen flags.</param>
        internal void SetPen(uint id, uint flags, uint pressure, uint penFlags = 0)
        {
            Types[id] = PointerMessageDecoder.PenType;
            Pens[id] = new()
            {
                Pointer = new() { PointerId = id, PointerFlags = flags, PixelLocation = new() { X = ScreenX, Y = ScreenY } },
                PenFlags = penFlags,
                PenMask = PointerMessageDecoder.PenPressureMask | PointerMessageDecoder.PenTiltXMask | PointerMessageDecoder.PenTiltYMask,
                Pressure = pressure,
                TiltX = TiltX,
                TiltY = TiltY,
            };
        }

        /// <summary>Sets the state of a touch contact.</summary>
        /// <param name="id">The pointer identifier.</param>
        /// <param name="flags">The pointer flags.</param>
        internal void SetTouch(uint id, uint flags)
        {
            Types[id] = PointerMessageDecoder.TouchType;
            Touches[id] = new() { Pointer = new() { PointerId = id, PointerFlags = flags, PixelLocation = new() { X = ScreenX, Y = ScreenY } } };
        }

        /// <summary>Sets the state of a touch contact that reports its contact area.</summary>
        /// <param name="id">The pointer identifier.</param>
        /// <param name="flags">The pointer flags.</param>
        /// <param name="contact">The contact area in screen pixels.</param>
        /// <param name="mask">The TOUCH_MASK_ values.</param>
        internal void SetTouchArea(uint id, uint flags, NativeRect contact, uint mask)
        {
            Types[id] = PointerMessageDecoder.TouchType;
            Touches[id] = new()
            {
                Pointer = new() { PointerId = id, PointerFlags = flags, PixelLocation = new() { X = ScreenX, Y = ScreenY } },
                TouchMask = mask,
                Contact = contact,
            };
        }
    }
}
