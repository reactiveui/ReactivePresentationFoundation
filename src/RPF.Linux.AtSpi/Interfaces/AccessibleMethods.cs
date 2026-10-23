// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility.Mirror;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Interfaces;

/// <summary>Answers the methods of <c>org.a11y.atspi.Accessible</c>, which every node has.</summary>
internal static class AccessibleMethods
{
    /// <summary>The relation type for a node that is labelled by another.</summary>
    private const uint LabelledByRelation = 2;

    /// <summary>Answers a method.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    internal static void Handle(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("GetRole"u8))
        {
            call.ReplyUInt32(RoleOf(in call));
        }
        else if (member.SequenceEqual("GetState"u8))
        {
            ReplyState(in call);
        }
        else if (member.SequenceEqual("GetChildren"u8))
        {
            ReplyChildren(in call);
        }
        else if (member.SequenceEqual("GetChildAtIndex"u8))
        {
            ReplyChildAt(in call, reader.ReadInt32());
        }
        else if (member.SequenceEqual("GetIndexInParent"u8))
        {
            call.ReplyInt32(IndexInParent(in call));
        }
        else if (member.SequenceEqual("GetAttributes"u8))
        {
            ReplyAttributes(in call);
        }
        else
        {
            HandleOther(in call, member, ref reader);
        }
    }

    /// <summary>Reads one value of the node under the store lock.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="call">The request.</param>
    /// <param name="read">The reader, a static lambda so no closure is made.</param>
    /// <returns>The value.</returns>
    internal static T Read<T>(in AtSpiCall call, NodeReader<T> read)
    {
        lock (call.Store.Gate)
        {
            return read(ref call.Store.At(call.Slot));
        }
    }

    /// <summary>Answers the less common methods.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    private static void HandleOther(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("GetRoleName"u8) || member.SequenceEqual("GetLocalizedRoleName"u8))
        {
            call.ReplyString(AtSpiRoles.NameOf(RoleOf(in call)));
        }
        else if (member.SequenceEqual("GetApplication"u8))
        {
            call.ReplyReference(NodeStore.RootSlot);
        }
        else if (member.SequenceEqual("GetRelationSet"u8))
        {
            ReplyRelations(in call);
        }
        else if (member.SequenceEqual("GetInterfaces"u8))
        {
            ReplyInterfaces(in call);
        }
        else if (member.SequenceEqual("GetAttributeValue"u8))
        {
            ReplyAttributeValue(in call, reader.ReadStringAsSpan());
        }
        else
        {
            call.ReplyUnknownMethod();
        }
    }

    /// <summary>Gets the AT-SPI role of the node.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The role number.</returns>
    private static uint RoleOf(in AtSpiCall call)
    {
        lock (call.Store.Gate)
        {
            return AtSpiRoles.Of(call.Store, call.Slot);
        }
    }

    /// <summary>Replies with the node's state set as two 32 bit numbers.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyState(in AtSpiCall call)
    {
        var (low, high) = AtSpiStateMap.Split(AtSpiStateMap.ToAtSpi(Read(in call, static (ref NodeData node) => node.States)));
        var writer = call.Context.CreateReplyWriter("au");
        try
        {
            var start = writer.WriteArrayStart(DBusType.UInt32);
            writer.WriteUInt32(low);
            writer.WriteUInt32(high);
            writer.WriteArrayEnd(start);
            call.Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with all the children.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyChildren(in AtSpiCall call)
    {
        var writer = call.Context.CreateReplyWriter("a(so)");
        try
        {
            lock (call.Store.Gate)
            {
                var start = writer.WriteArrayStart(DBusType.Struct);
                foreach (var child in call.Store.At(call.Slot).Children)
                {
                    call.WriteReference(ref writer, child);
                }

                writer.WriteArrayEnd(start);
            }

            call.Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with one child.</summary>
    /// <param name="call">The request.</param>
    /// <param name="index">The child's index.</param>
    private static void ReplyChildAt(in AtSpiCall call, int index)
    {
        int child;
        lock (call.Store.Gate)
        {
            var children = call.Store.At(call.Slot).Children;
            child = (uint)index < (uint)children.Length ? children[index] : -1;
        }

        if (child < 0)
        {
            call.ReplyInvalidArgs("There is no child at that index.");
            return;
        }

        call.ReplyReference(child);
    }

    /// <summary>Finds the node's index among its parent's children.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The index, or -1 for the application.</returns>
    private static int IndexInParent(in AtSpiCall call)
    {
        lock (call.Store.Gate)
        {
            var parent = call.Store.At(call.Slot).Parent;
            return parent < 0 ? -1 : Array.IndexOf(call.Store.At(parent).Children, call.Slot);
        }
    }

    /// <summary>Replies with the node's attributes, written straight into the message.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyAttributes(in AtSpiCall call)
    {
        var writer = call.Context.CreateReplyWriter("a{ss}");
        try
        {
            lock (call.Store.Gate)
            {
                ref var node = ref call.Store.At(call.Slot);
                var start = writer.WriteDictionaryStart();
                for (var slot = 0; slot < AtSpiAttributes.SlotCount; slot++)
                {
                    if (!AtSpiAttributes.TryGet(ref node, slot, out var key, out var value))
                    {
                        continue;
                    }

                    writer.WriteDictionaryEntryStart();
                    writer.WriteString(key);
                    writer.WriteString(value);
                }

                writer.WriteDictionaryEnd(start);
            }

            call.Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with the value of one attribute.</summary>
    /// <param name="call">The request.</param>
    /// <param name="name">The attribute name as UTF-8.</param>
    private static void ReplyAttributeValue(in AtSpiCall call, ReadOnlySpan<byte> name)
    {
        var found = string.Empty;
        lock (call.Store.Gate)
        {
            ref var node = ref call.Store.At(call.Slot);
            for (var slot = 0; slot < AtSpiAttributes.SlotCount; slot++)
            {
                if (AtSpiAttributes.TryGet(ref node, slot, out var key, out var value) && KeyEquals(key, name))
                {
                    found = value;
                    break;
                }
            }
        }

        call.ReplyString(found);
    }

    /// <summary>Compares an attribute name with UTF-8 text without allocating.</summary>
    /// <param name="key">The attribute name.</param>
    /// <param name="utf8">The UTF-8 name from the request.</param>
    /// <returns>Whether they are the same.</returns>
    private static bool KeyEquals(string key, ReadOnlySpan<byte> utf8)
    {
        Span<byte> buffer = stackalloc byte[64];
        return System.Text.Encoding.UTF8.TryGetBytes(key, buffer, out var written) && buffer[..written].SequenceEqual(utf8);
    }

    /// <summary>Replies with the relations of the node: the label that names it, when it has one.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyRelations(in AtSpiCall call)
    {
        var writer = call.Context.CreateReplyWriter("a(ua(so))");
        try
        {
            lock (call.Store.Gate)
            {
                var labeller = call.Store.At(call.Slot).LabelledBy;
                var relations = writer.WriteArrayStart(DBusType.Struct);
                if (labeller >= 0)
                {
                    writer.WriteStructureStart();
                    writer.WriteUInt32(LabelledByRelation);
                    var targets = writer.WriteArrayStart(DBusType.Struct);
                    call.WriteReference(ref writer, labeller);
                    writer.WriteArrayEnd(targets);
                }

                writer.WriteArrayEnd(relations);
            }

            call.Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with the names of the interfaces the node offers.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyInterfaces(in AtSpiCall call)
    {
        var offered = Read(in call, static (ref NodeData node) => AtSpiInterfaceTable.OfNode(ref node));
        var writer = call.Context.CreateReplyWriter("as");
        try
        {
            var start = writer.WriteArrayStart(DBusType.String);
            foreach (var descriptor in AtSpiInterfaceTable.All)
            {
                if ((offered & descriptor.Flag) != 0)
                {
                    writer.WriteString(descriptor.Name);
                }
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
