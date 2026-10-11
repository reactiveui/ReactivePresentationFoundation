// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Input;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>
/// Turns the WM_POINTER messages of a window that belong to a pen or a touch contact into host packets, without calling the operating system.
/// Mouse pointers are left to the WM_MOUSE messages: the host does not call EnableMouseInPointer, as WPF does not.
/// </summary>
internal sealed class PointerMessageDecoder
{
    /// <summary>The PT_TOUCH pointer type.</summary>
    internal const uint TouchType = 2;

    /// <summary>The PT_PEN pointer type.</summary>
    internal const uint PenType = 3;

    /// <summary>The POINTER_FLAG_INRANGE flag.</summary>
    internal const uint InRangeFlag = 0x2;

    /// <summary>The POINTER_FLAG_INCONTACT flag.</summary>
    internal const uint InContactFlag = 0x4;

    /// <summary>The POINTER_FLAG_CANCELED flag.</summary>
    internal const uint CanceledFlag = 0x8000;

    /// <summary>The PEN_FLAG_BARREL flag.</summary>
    internal const uint PenBarrelFlag = 0x1;

    /// <summary>The PEN_FLAG_INVERTED flag.</summary>
    internal const uint PenInvertedFlag = 0x2;

    /// <summary>The PEN_FLAG_ERASER flag.</summary>
    internal const uint PenEraserFlag = 0x4;

    /// <summary>The PEN_MASK_PRESSURE flag.</summary>
    internal const uint PenPressureMask = 0x1;

    /// <summary>The PEN_MASK_TILT_X flag.</summary>
    internal const uint PenTiltXMask = 0x4;

    /// <summary>The PEN_MASK_TILT_Y flag.</summary>
    internal const uint PenTiltYMask = 0x8;

    /// <summary>The TOUCH_MASK_CONTACTAREA flag.</summary>
    internal const uint TouchContactAreaMask = 0x1;

    /// <summary>The TOUCH_MASK_PRESSURE flag.</summary>
    internal const uint TouchPressureMask = 0x4;

    /// <summary>The highest pressure that Windows reports.</summary>
    internal const float MaximumPressure = 1024F;

    /// <summary>The pressure that is reported for a pen that touches while Windows gives no pressure.</summary>
    internal const float DefaultPressure = 0.5F;

    /// <summary>The mask of the pointer identifier in the word parameter of a pointer message.</summary>
    private const nuint PointerIdMask = 0xFFFF;

    /// <summary>The host button of a press and a release, which is the tip of a pen and a touch contact.</summary>
    private const uint TipButton = 1;

    /// <summary>Stores the packets that were decoded and not yet dequeued.</summary>
    private readonly Queue<InputPacket> _packets = new();

    /// <summary>Stores the pointers that are down.</summary>
    private readonly HashSet<uint> _down = [];

    /// <summary>Takes the oldest decoded packet.</summary>
    /// <param name="packet">The packet.</param>
    /// <returns>True when a packet was waiting.</returns>
    internal bool TryDequeue(out InputPacket packet) => _packets.TryDequeue(out packet);

    /// <summary>Decodes one pointer message.</summary>
    /// <param name="message">The window message, which is one of the WM_POINTER messages.</param>
    /// <param name="wordParameter">The word parameter of the message, whose low word is the pointer identifier.</param>
    /// <param name="reader">The reader of the pointer information.</param>
    /// <returns>True when the pointer is a pen or touch pointer that the host handled, so that the default procedure must not see the message and create mouse messages for it.</returns>
    internal bool Handle(uint message, nuint wordParameter, IPointerInfoReader reader)
    {
        var id = (uint)(wordParameter & PointerIdMask);
        if (!reader.TryReadType(id, out var type))
        {
            return false;
        }

        return type == PenType ? HandlePen(message, id, reader) : type == TouchType && HandleTouch(message, id, reader);
    }

    /// <summary>Gets the pressure of a pen message.</summary>
    /// <param name="pen">The state of the pen.</param>
    /// <param name="contact">Whether the pen touches the surface.</param>
    /// <returns>The pressure from 0 to 1.</returns>
    private static float PenPressure(NativePointerPenInfo pen, bool contact)
    {
        if ((pen.PenMask & PenPressureMask) != 0)
        {
            return Math.Min(pen.Pressure / MaximumPressure, 1F);
        }

        return contact ? DefaultPressure : 0F;
    }

    /// <summary>Decodes a message of a pen.</summary>
    /// <param name="message">The window message.</param>
    /// <param name="id">The pointer identifier.</param>
    /// <param name="reader">The reader of the pointer information.</param>
    /// <returns>True when the message was handled.</returns>
    private bool HandlePen(uint message, uint id, IPointerInfoReader reader)
    {
        if (!reader.TryReadPen(id, out var pen) || !reader.TryScreenToClient(pen.Pointer.PixelLocation, out var x, out var y))
        {
            return false;
        }

        var flags = pen.Pointer.PointerFlags;
        var contact = (flags & InContactFlag) != 0;
        var penFlags = ((pen.PenFlags & PenBarrelFlag) != 0 ? InputPacket.PenBarrel : 0U)
            | ((pen.PenFlags & (PenInvertedFlag | PenEraserFlag)) != 0 ? InputPacket.PenInverted : 0U);
        var packet = new InputPacket
        {
            Category = InputPacket.PointerCategory,
            Device = InputPacket.DevicePen,
            PointerId = id,
            X = x,
            Y = y,
            PenFlags = penFlags,
            Pressure = PenPressure(pen, contact),
            TiltX = (pen.PenMask & PenTiltXMask) != 0 ? pen.TiltX : 0,
            TiltY = (pen.PenMask & PenTiltYMask) != 0 ? pen.TiltY : 0,
        };
        Enqueue(PenKinds(message, id, flags), packet);
        return true;
    }

    /// <summary>Decodes a message of a touch contact.</summary>
    /// <param name="message">The window message.</param>
    /// <param name="id">The pointer identifier.</param>
    /// <param name="reader">The reader of the pointer information.</param>
    /// <returns>True when the message was handled.</returns>
    private bool HandleTouch(uint message, uint id, IPointerInfoReader reader)
    {
        if (!reader.TryReadTouch(id, out var touch) || !reader.TryScreenToClient(touch.Pointer.PixelLocation, out var x, out var y))
        {
            return false;
        }

        var packet = new InputPacket
        {
            Category = InputPacket.PointerCategory,
            Device = InputPacket.DeviceTouch,
            PointerId = id,
            X = x,
            Y = y,
            Pressure = (touch.TouchMask & TouchPressureMask) != 0 ? Math.Min(touch.Pressure / MaximumPressure, 1F) : 1F,
            ContactWidth = (touch.TouchMask & TouchContactAreaMask) != 0 ? Math.Max(touch.Contact.Width, 0) : 0,
            ContactHeight = (touch.TouchMask & TouchContactAreaMask) != 0 ? Math.Max(touch.Contact.Height, 0) : 0,
        };
        Enqueue(TouchKinds(message, id, touch.Pointer.PointerFlags), packet);
        return true;
    }

    /// <summary>Gets the host kinds that a pen message becomes.</summary>
    /// <param name="message">The window message.</param>
    /// <param name="id">The pointer identifier.</param>
    /// <param name="flags">The pointer flags.</param>
    /// <returns>The kinds in the order they are queued; empty when the message adds nothing.</returns>
    private uint[] PenKinds(uint message, uint id, uint flags)
    {
        if ((flags & CanceledFlag) != 0 || message == Win32.WmPointerCaptureChanged)
        {
            return _down.Remove(id) ? [InputPacket.PointerCanceled] : [];
        }

        return message switch
        {
            Win32.WmPointerEnter => (flags & InRangeFlag) != 0 ? [InputPacket.PointerProximityEntered] : [],
            Win32.WmPointerLeave => _down.Remove(id) ? [InputPacket.PointerCanceled, InputPacket.PointerProximityLeft] : [InputPacket.PointerProximityLeft],
            Win32.WmPointerDown => _down.Add(id) ? [InputPacket.PointerPressed] : [InputPacket.PointerMoved],
            Win32.WmPointerUp => _down.Remove(id) ? [InputPacket.PointerReleased] : [],
            Win32.WmPointerUpdate => [InputPacket.PointerMoved],
            _ => [],
        };
    }

    /// <summary>Gets the host kinds that a touch message becomes.</summary>
    /// <param name="message">The window message.</param>
    /// <param name="id">The pointer identifier.</param>
    /// <param name="flags">The pointer flags.</param>
    /// <returns>The kinds in the order they are queued; empty when the message adds nothing.</returns>
    private uint[] TouchKinds(uint message, uint id, uint flags)
    {
        if ((flags & CanceledFlag) != 0 || message is Win32.WmPointerCaptureChanged or Win32.WmPointerLeave)
        {
            return _down.Remove(id) ? [InputPacket.PointerCanceled] : [];
        }

        return message switch
        {
            Win32.WmPointerDown => _down.Add(id) ? [InputPacket.PointerPressed] : [InputPacket.PointerMoved],
            Win32.WmPointerUp => _down.Remove(id) ? [InputPacket.PointerReleased] : [],
            Win32.WmPointerUpdate => _down.Contains(id) ? [InputPacket.PointerMoved] : [],
            _ => [],
        };
    }

    /// <summary>Queues one packet for each kind.</summary>
    /// <param name="kinds">The kinds.</param>
    /// <param name="template">The packet that the kinds are applied to.</param>
    private void Enqueue(uint[] kinds, InputPacket template)
    {
        foreach (var kind in kinds)
        {
            var packet = template;
            packet.Kind = kind;
            packet.Button = kind is InputPacket.PointerPressed or InputPacket.PointerReleased ? TipButton : 0;
            if (kind is InputPacket.PointerReleased or InputPacket.PointerCanceled or InputPacket.PointerProximityLeft)
            {
                packet.Pressure = 0;
            }

            _packets.Enqueue(packet);
        }
    }
}
