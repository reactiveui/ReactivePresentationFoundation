// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Interfaces;

/// <summary>Answers the methods of <c>org.a11y.atspi.EditableText</c>: changing the text of a node a screen reader dictates into.</summary>
internal static class EditableTextMethods
{
    /// <summary>Answers a method.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    internal static void Handle(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("SetTextContents"u8))
        {
            call.ReplyBool(call.Mirror.Requests.SetText(call.Slot, reader.ReadString()));
        }
        else if (member.SequenceEqual("InsertText"u8))
        {
            var position = reader.ReadInt32();
            call.ReplyBool(call.Mirror.Requests.InsertText(call.Slot, position, reader.ReadString()));
        }
        else if (member.SequenceEqual("DeleteText"u8) || member.SequenceEqual("CutText"u8))
        {
            call.ReplyBool(call.Mirror.Requests.DeleteText(call.Slot, reader.ReadInt32(), reader.ReadInt32()));
        }
        else if (member.SequenceEqual("CopyText"u8) || member.SequenceEqual("PasteText"u8))
        {
            call.ReplyBool(false);
        }
        else
        {
            call.ReplyUnknownMethod();
        }
    }
}
