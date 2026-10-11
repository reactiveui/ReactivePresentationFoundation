// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Interfaces;

/// <summary>Answers the methods of <c>org.a11y.atspi.Action</c>: what a node does when it is activated.</summary>
internal static class ActionMethods
{
    /// <summary>Answers a method.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    internal static void Handle(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("DoAction"u8))
        {
            call.ReplyBool(call.Mirror.Requests.DoAction(call.Slot, reader.ReadInt32()));
        }
        else if (member.SequenceEqual("GetActions"u8))
        {
            ReplyActions(in call);
        }
        else if (member.SequenceEqual("GetName"u8) || member.SequenceEqual("GetDescription"u8) || member.SequenceEqual("GetLocalizedName"u8))
        {
            call.ReplyString(NameAt(in call, reader.ReadInt32()));
        }
        else if (member.SequenceEqual("GetKeyBinding"u8))
        {
            call.ReplyString(string.Empty);
        }
        else
        {
            call.ReplyUnknownMethod();
        }
    }

    /// <summary>Gets the number of actions of the node.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The number of actions.</returns>
    internal static int Count(in AtSpiCall call) => AccessibleActionTable.Count(AccessibleMethods.Read(in call, static (ref NodeData node) => node.Actions));

    /// <summary>Gets the name of an action.</summary>
    /// <param name="call">The request.</param>
    /// <param name="index">The action's number.</param>
    /// <returns>The name, or an empty string when there is no such action.</returns>
    private static string NameAt(in AtSpiCall call, int index) =>
        AccessibleActionTable.NameOf(AccessibleActionTable.At(AccessibleMethods.Read(in call, static (ref NodeData node) => node.Actions), index));

    /// <summary>Replies with every action as a name, a description and a key binding.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyActions(in AtSpiCall call)
    {
        var actions = AccessibleMethods.Read(in call, static (ref NodeData node) => node.Actions);
        var writer = call.Context.CreateReplyWriter("a(sss)");
        try
        {
            var start = writer.WriteArrayStart(DBusType.Struct);
            for (var index = 0; index < AccessibleActionTable.Count(actions); index++)
            {
                var name = AccessibleActionTable.NameOf(AccessibleActionTable.At(actions, index));
                writer.WriteStructureStart();
                writer.WriteString(name);
                writer.WriteString(name);
                writer.WriteString(string.Empty);
            }

            writer.WriteArrayEnd(start);
            call.Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }
}
