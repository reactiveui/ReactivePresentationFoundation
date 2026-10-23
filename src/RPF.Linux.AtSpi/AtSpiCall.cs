// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility.Mirror;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi;

/// <summary>
/// One request from a screen reader to one node, with the helpers that write the replies. Replies are built in pooled buffers and sent after
/// the store lock is released, so a slow socket never holds up the UI thread.
/// </summary>
internal readonly ref struct AtSpiCall
{
    /// <summary>The D-Bus error for an element that no longer exists.</summary>
    internal const string UnknownObjectError = "org.freedesktop.DBus.Error.UnknownObject";

    /// <summary>The D-Bus error for arguments that are wrong.</summary>
    internal const string InvalidArgsError = "org.freedesktop.DBus.Error.InvalidArgs";

    /// <summary>Initializes a new instance of the <see cref="AtSpiCall"/> struct.</summary>
    /// <param name="mirror">The mirror the node belongs to.</param>
    /// <param name="slot">The node the request is for.</param>
    /// <param name="context">The request's reply handle.</param>
    internal AtSpiCall(TreeMirror mirror, int slot, MethodContext context)
    {
        Mirror = mirror;
        Slot = slot;
        Context = context;
    }

    /// <summary>Gets the mirror the node belongs to.</summary>
    internal TreeMirror Mirror { get; }

    /// <summary>Gets the node the request is for.</summary>
    internal int Slot { get; }

    /// <summary>Gets the request's reply handle.</summary>
    internal MethodContext Context { get; }

    /// <summary>Gets the nodes.</summary>
    internal NodeStore Store => Mirror.Store;

    /// <summary>Gets the backend, which knows the bus name that references to nodes carry.</summary>
    internal AtSpiBackend Backend => (AtSpiBackend)Store.Backend!;

    /// <summary>Writes a rectangle as four numbers in a structure.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="x">Pixels from the left.</param>
    /// <param name="y">Pixels from the top.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal static void WriteRectangle(ref MessageWriter writer, int x, int y, int width, int height)
    {
        writer.WriteStructureStart();
        writer.WriteInt32(x);
        writer.WriteInt32(y);
        writer.WriteInt32(width);
        writer.WriteInt32(height);
    }

    /// <summary>Writes a reference to a node as the structure AT-SPI calls a reference: the bus name and the object path.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="slot">The node, or a negative number for no node. The caller holds the store lock.</param>
    internal void WriteReference(ref MessageWriter writer, int slot)
    {
        writer.WriteStructureStart();
        if (slot < 0)
        {
            writer.WriteString(string.Empty);
            writer.WriteObjectPath(AtSpiNames.NullPath);
            return;
        }

        writer.WriteString(Backend.BusName);
        writer.WriteObjectPath(AtSpiBackend.PathOf(Store, slot));
    }

    /// <summary>Replies with a string.</summary>
    /// <param name="value">The string.</param>
    internal void ReplyString(string value)
    {
        using var writer = Context.CreateReplyWriter("s");
        writer.WriteString(value);
        Context.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with a slice of text.</summary>
    /// <param name="value">The text.</param>
    internal void ReplyString(ReadOnlySpan<char> value)
    {
        using var writer = Context.CreateReplyWriter("s");
        writer.WriteString(value);
        Context.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with a 32 bit number.</summary>
    /// <param name="value">The number.</param>
    internal void ReplyInt32(int value)
    {
        using var writer = Context.CreateReplyWriter("i");
        writer.WriteInt32(value);
        Context.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with an unsigned 32 bit number.</summary>
    /// <param name="value">The number.</param>
    internal void ReplyUInt32(uint value)
    {
        using var writer = Context.CreateReplyWriter("u");
        writer.WriteUInt32(value);
        Context.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with a boolean.</summary>
    /// <param name="value">The value.</param>
    internal void ReplyBool(bool value)
    {
        using var writer = Context.CreateReplyWriter("b");
        writer.WriteBool(value);
        Context.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with a double.</summary>
    /// <param name="value">The value.</param>
    internal void ReplyDouble(double value)
    {
        using var writer = Context.CreateReplyWriter("d");
        writer.WriteDouble(value);
        Context.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with two 32 bit numbers.</summary>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    internal void ReplyInt32Pair(int first, int second)
    {
        using var writer = Context.CreateReplyWriter("ii");
        writer.WriteInt32(first);
        writer.WriteInt32(second);
        Context.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with a reference to a node.</summary>
    /// <param name="slot">The node, or -1 for none.</param>
    internal void ReplyReference(int slot)
    {
        var writer = Context.CreateReplyWriter("(so)");
        try
        {
            lock (Store.Gate)
            {
                WriteReference(ref writer, slot);
            }

            Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with a rectangle.</summary>
    /// <param name="x">Pixels from the left.</param>
    /// <param name="y">Pixels from the top.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void ReplyRectangle(int x, int y, int width, int height)
    {
        var writer = Context.CreateReplyWriter("(iiii)");
        try
        {
            WriteRectangle(ref writer, x, y, width, height);
            Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with an empty string to string map.</summary>
    internal void ReplyEmptyStringMap()
    {
        var writer = Context.CreateReplyWriter("a{ss}");
        try
        {
            var start = writer.WriteDictionaryStart();
            writer.WriteDictionaryEnd(start);
            Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with an error for arguments that are wrong.</summary>
    /// <param name="message">What was wrong.</param>
    internal void ReplyInvalidArgs(string message) => Context.ReplyError(InvalidArgsError, message);

    /// <summary>Replies with an error that says the request is not understood.</summary>
    internal void ReplyUnknownMethod() => Context.ReplyUnknownMethodError();

    /// <summary>Checks that the node offers an interface.</summary>
    /// <param name="offered">The interface.</param>
    /// <returns>Whether the node offers it.</returns>
    internal bool Offers(AtSpiInterfaces offered)
    {
        lock (Store.Gate)
        {
            return (AtSpiInterfaceTable.OfNode(ref Store.At(Slot)) & offered) != 0;
        }
    }
}
