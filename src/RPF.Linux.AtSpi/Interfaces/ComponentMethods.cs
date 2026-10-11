// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Interfaces;

/// <summary>Answers the methods of <c>org.a11y.atspi.Component</c>: where a node is and how to move focus to it.</summary>
internal static class ComponentMethods
{
    /// <summary>The layer of ordinary controls, which AT-SPI calls the widget layer.</summary>
    private const uint WidgetLayer = 3;

    /// <summary>Answers a method.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    internal static void Handle(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("GetExtents"u8))
        {
            ReplyExtents(in call, reader.ReadUInt32());
        }
        else if (member.SequenceEqual("GetPosition"u8))
        {
            var (x, y, _, _) = ExtentsOf(in call, reader.ReadUInt32());
            call.ReplyInt32Pair(x, y);
        }
        else if (member.SequenceEqual("GetSize"u8))
        {
            var (_, _, width, height) = ExtentsOf(in call, AtSpiGeometry.ScreenCoordinates);
            call.ReplyInt32Pair(width, height);
        }
        else if (member.SequenceEqual("Contains"u8))
        {
            ReplyContains(in call, reader.ReadInt32(), reader.ReadInt32(), reader.ReadUInt32());
        }
        else if (member.SequenceEqual("GetAccessibleAtPoint"u8))
        {
            ReplyAtPoint(in call, reader.ReadInt32(), reader.ReadInt32(), reader.ReadUInt32());
        }
        else
        {
            HandleOther(in call, member);
        }
    }

    /// <summary>Answers the methods that do not read a position.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    private static void HandleOther(in AtSpiCall call, ReadOnlySpan<byte> member)
    {
        if (member.SequenceEqual("GrabFocus"u8))
        {
            call.ReplyBool(call.Mirror.Requests.GrabFocus(call.Slot));
        }
        else if (member.SequenceEqual("GetLayer"u8))
        {
            call.ReplyUInt32(WidgetLayer);
        }
        else if (member.SequenceEqual("GetMDIZOrder"u8))
        {
            using var writer = call.Context.CreateReplyWriter("n");
            writer.WriteInt16(0);
            call.Context.Reply(writer.CreateMessage());
        }
        else if (member.SequenceEqual("GetAlpha"u8))
        {
            call.ReplyDouble(1D);
        }
        else if (member.SequenceEqual("SetExtents"u8) || member.SequenceEqual("SetPosition"u8) || member.SequenceEqual("SetSize"u8)
            || member.SequenceEqual("ScrollTo"u8) || member.SequenceEqual("ScrollToPoint"u8))
        {
            call.ReplyBool(false);
        }
        else
        {
            call.ReplyUnknownMethod();
        }
    }

    /// <summary>Gets the position and size of the node in a coordinate space.</summary>
    /// <param name="call">The request.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    /// <returns>The position and size.</returns>
    private static (int X, int Y, int Width, int Height) ExtentsOf(in AtSpiCall call, uint coordinateType)
    {
        lock (call.Store.Gate)
        {
            return AtSpiGeometry.Extents(call.Store, call.Slot, coordinateType);
        }
    }

    /// <summary>Replies with the node's position and size.</summary>
    /// <param name="call">The request.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    private static void ReplyExtents(in AtSpiCall call, uint coordinateType)
    {
        var (x, y, width, height) = ExtentsOf(in call, coordinateType);
        call.ReplyRectangle(x, y, width, height);
    }

    /// <summary>Replies whether a point is inside the node.</summary>
    /// <param name="call">The request.</param>
    /// <param name="x">Pixels from the left of the coordinate space.</param>
    /// <param name="y">Pixels from the top of the coordinate space.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    private static void ReplyContains(in AtSpiCall call, int x, int y, uint coordinateType)
    {
        var (left, top, width, height) = ExtentsOf(in call, coordinateType);
        call.ReplyBool(x >= left && y >= top && x < left + width && y < top + height);
    }

    /// <summary>Replies with the deepest node at a point.</summary>
    /// <param name="call">The request.</param>
    /// <param name="x">Pixels from the left of the coordinate space.</param>
    /// <param name="y">Pixels from the top of the coordinate space.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    private static void ReplyAtPoint(in AtSpiCall call, int x, int y, uint coordinateType)
    {
        int hit;
        lock (call.Store.Gate)
        {
            var (originX, originY) = AtSpiGeometry.OriginOf(call.Store, call.Slot, coordinateType);
            var (nodeX, nodeY) = AtSpiGeometry.Absolute(call.Store, call.Slot);
            hit = AtSpiGeometry.HitTest(call.Store, call.Slot, nodeX, nodeY, originX + x, originY + y);
        }

        call.ReplyReference(hit);
    }
}
