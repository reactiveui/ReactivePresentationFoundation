// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks the wire encoding of the xdg-toplevel-icon-v1 requests and events, and the buffers that an icon sends.</summary>
public sealed class ToplevelIconProtocolTests
{
    /// <summary>The byte size of a protocol word.</summary>
    private const int WordBytes = sizeof(uint);

    /// <summary>The byte size of a protocol header.</summary>
    private const int HeaderBytes = 2 * WordBytes;

    /// <summary>The shift of the message size in the header.</summary>
    private const int SizeShift = 16;

    /// <summary>The mask of the opcode in the header.</summary>
    private const uint OpcodeMask = 0xFFFF;

    /// <summary>The create_icon request opcode.</summary>
    private const uint CreateIconOpcode = 1;

    /// <summary>The set_icon request opcode.</summary>
    private const uint SetIconOpcode = 2;

    /// <summary>The add_buffer request opcode.</summary>
    private const uint AddBufferOpcode = 2;

    /// <summary>The set_name request opcode.</summary>
    private const uint SetNameOpcode = 1;

    /// <summary>The wl_shm create_pool request opcode.</summary>
    private const uint CreatePoolOpcode = 0;

    /// <summary>The wl_shm_pool create_buffer request opcode.</summary>
    private const uint CreateBufferOpcode = 0;

    /// <summary>The wl_shm_pool destroy request opcode.</summary>
    private const uint PoolDestroyOpcode = 1;

    /// <summary>The icon_size event opcode.</summary>
    private const int IconSizeEvent = 0;

    /// <summary>The done event opcode.</summary>
    private const int DoneEvent = 1;

    /// <summary>The side of the smaller icon buffer.</summary>
    private const int SmallSide = 16;

    /// <summary>The side of the larger icon buffer.</summary>
    private const int LargeSide = 32;

    /// <summary>The width of the image that the icon shows.</summary>
    private const int ImageWidth = 3;

    /// <summary>The height of the image that the icon shows.</summary>
    private const int ImageHeight = 2;

    /// <summary>The bytes in one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The number of words of a request with two arguments.</summary>
    private const int TwoWords = 2;

    /// <summary>The index of the width argument of a create_buffer request.</summary>
    private const int WidthWord = 2;

    /// <summary>The index of the height argument of a create_buffer request.</summary>
    private const int HeightWord = 3;

    /// <summary>The index of the stride argument of a create_buffer request.</summary>
    private const int StrideWord = 4;

    /// <summary>The index of the format argument of a create_buffer request.</summary>
    private const int FormatWord = 5;

    /// <summary>The index of the create_buffer request of the small buffer.</summary>
    private const int SmallBuffer = 2;

    /// <summary>The index of the create_buffer request of the large buffer.</summary>
    private const int LargeBuffer = 4;

    /// <summary>The index of the add_buffer request of the small buffer.</summary>
    private const int SmallAdd = 3;

    /// <summary>The index of the add_buffer request of the large buffer.</summary>
    private const int LargeAdd = 5;

    /// <summary>The index of the request that destroys the pool.</summary>
    private const int PoolDestroy = 6;

    /// <summary>The number of requests that the icon sends.</summary>
    private const int MessageCount = 7;

    /// <summary>The size of the buffer that reads the requests of the client.</summary>
    private const int ReceiveChunkBytes = 4096;

    /// <summary>The icon name that the checks send.</summary>
    private const string IconName = "rpf-app";

    /// <summary>The create_icon request carries the id of the new icon.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ManagerCreatesAnIconWithANewId()
    {
        using var connection = NewConnection();
        var manager = new XdgToplevelIconManagerV1(connection);

        var icon = manager.CreateIcon();
        var request = connection.Writer.Written.ToArray();

        await Assert.That(request.Length).IsEqualTo(HeaderBytes + WordBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request)).IsEqualTo(manager.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(CreateIconOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes))).IsEqualTo(icon.Id);
    }

    /// <summary>The set_icon request carries the toplevel and the icon, and the object zero when the icon is removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetIconCarriesTheToplevelAndTheIconOrNone()
    {
        using var connection = NewConnection();
        var manager = new XdgToplevelIconManagerV1(connection);
        var toplevel = new XdgToplevel(connection);
        var icon = new XdgToplevelIconV1(connection);

        manager.SetIcon(toplevel, icon);
        manager.SetIcon(toplevel, null);
        var written = connection.Writer.Written.ToArray();
        const int Second = HeaderBytes + (TwoWords * WordBytes);

        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(SetIconOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(HeaderBytes))).IsEqualTo(toplevel.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(icon.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(Second + WordBytes)) & OpcodeMask).IsEqualTo(SetIconOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(Second + HeaderBytes))).IsEqualTo(toplevel.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(written.AsSpan(Second + HeaderBytes + WordBytes))).IsEqualTo(0U);
    }

    /// <summary>The icon_size events are collected until the done event.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AnnouncedSizesAreCollectedUntilDone()
    {
        using var connection = NewConnection();
        var manager = new XdgToplevelIconManagerV1(connection);

        Dispatch(manager, IconSizeEvent, SmallSide);
        Dispatch(manager, IconSizeEvent, LargeSide);
        var doneBefore = manager.Done;
        Dispatch(manager, DoneEvent);

        await Assert.That(manager.IconSizes).IsEquivalentTo([SmallSide, LargeSide]);
        await Assert.That(doneBefore).IsFalse();
        await Assert.That(manager.Done).IsTrue();
    }

    /// <summary>The add_buffer and set_name requests carry the buffer, the scale and the name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IconRequestsCarryTheBufferTheScaleAndTheName()
    {
        using var connection = NewConnection();
        var icon = new XdgToplevelIconV1(connection);
        var buffer = new WlBuffer(connection);

        icon.AddBuffer(buffer, 1);
        var first = connection.Writer.Written.ToArray();
        icon.SetName(IconName);
        var second = connection.Writer.Written.ToArray().AsMemory(first.Length);

        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(first.AsSpan(WordBytes)) & OpcodeMask).IsEqualTo(AddBufferOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(first.AsSpan(HeaderBytes))).IsEqualTo(buffer.Id);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(first.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(1);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(second.Span.Slice(WordBytes)) & OpcodeMask).IsEqualTo(SetNameOpcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(second.Span.Slice(HeaderBytes))).IsEqualTo((uint)IconName.Length + 1);
        await Assert.That(System.Text.Encoding.UTF8.GetString(second.Span.Slice(HeaderBytes + WordBytes, IconName.Length))).IsEqualTo(IconName);
    }

    /// <summary>An icon sends one square shared-memory buffer for each announced side and adds each of them to the icon.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IconSendsOneSquareBufferForEachSide()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-icon-{Guid.NewGuid():N}.sock");
        using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listener.Bind(new UnixDomainSocketEndPoint(path));
        listener.Listen(1);
        try
        {
            using var clientSocket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            var accepting = listener.AcceptAsync();
            await clientSocket.ConnectAsync(new UnixDomainSocketEndPoint(path));
            using var server = await accepting;
            using var connection = new WaylandConnection(clientSocket);
            var shm = new WlShm(connection);
            var manager = new XdgToplevelIconManagerV1(connection);
            var bgra = new byte[ImageWidth * ImageHeight * BytesPerPixel];

            using var icon = new WaylandToplevelIcon(shm, manager, ImageWidth, ImageHeight, bgra, [SmallSide, LargeSide]);
            connection.Flush();
            await using var received = new MemoryStream();
            var chunk = new byte[ReceiveChunkBytes];
            do
            {
                var count = await server.ReceiveAsync(chunk);
                await received.WriteAsync(chunk.AsMemory(0, count));
            }
            while (server.Available > 0);

            var messages = Parse(received.ToArray());

            await Assert.That(messages.Count).IsEqualTo(MessageCount);
            await Assert.That(messages[0].Target).IsEqualTo(shm.Id);
            await Assert.That(messages[0].Opcode).IsEqualTo(CreatePoolOpcode);
            await Assert.That(messages[0].Words[1]).IsEqualTo((uint)((SmallSide * SmallSide) + (LargeSide * LargeSide)) * BytesPerPixel);
            await Assert.That(messages[1].Target).IsEqualTo(manager.Id);
            await Assert.That(messages[1].Opcode).IsEqualTo(CreateIconOpcode);
            await Assert.That(messages[1].Words[0]).IsEqualTo(icon.Icon.Id);
            await AssertBuffer(messages[SmallBuffer], offset: 0, side: SmallSide);
            await AssertBuffer(messages[LargeBuffer], offset: SmallSide * SmallSide * BytesPerPixel, side: LargeSide);
            await Assert.That(messages[SmallAdd].Target).IsEqualTo(icon.Icon.Id);
            await Assert.That(messages[SmallAdd].Opcode).IsEqualTo(AddBufferOpcode);
            await Assert.That(messages[SmallAdd].Words[0]).IsEqualTo(messages[SmallBuffer].Words[0]);
            await Assert.That(messages[SmallAdd].Words[1]).IsEqualTo(1U);
            await Assert.That(messages[LargeAdd].Words[0]).IsEqualTo(messages[LargeBuffer].Words[0]);
            await Assert.That(messages[PoolDestroy].Opcode).IsEqualTo(PoolDestroyOpcode);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Checks a create_buffer request of the icon pool.</summary>
    /// <param name="message">The request.</param>
    /// <param name="offset">The expected byte offset in the pool.</param>
    /// <param name="side">The expected square side.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertBuffer(Message message, int offset, int side)
    {
        await Assert.That(message.Opcode).IsEqualTo(CreateBufferOpcode);
        await Assert.That(message.Words[1]).IsEqualTo((uint)offset);
        await Assert.That(message.Words[WidthWord]).IsEqualTo((uint)side);
        await Assert.That(message.Words[HeightWord]).IsEqualTo((uint)side);
        await Assert.That(message.Words[StrideWord]).IsEqualTo((uint)(side * BytesPerPixel));
        await Assert.That(message.Words[FormatWord]).IsEqualTo(WlShm.Argb8888);
    }

    /// <summary>Splits a request stream into messages.</summary>
    /// <param name="bytes">The received bytes.</param>
    /// <returns>The messages in order.</returns>
    private static List<Message> Parse(ReadOnlySpan<byte> bytes)
    {
        var messages = new List<Message>();
        for (var position = 0; position < bytes.Length; position += messages[^1].Size)
        {
            var target = BinaryPrimitives.ReadUInt32LittleEndian(bytes[position..]);
            var word = BinaryPrimitives.ReadUInt32LittleEndian(bytes[(position + WordBytes)..]);
            var size = (int)(word >> SizeShift);
            var words = new uint[(size - HeaderBytes) / WordBytes];
            for (var index = 0; index < words.Length; index++)
            {
                words[index] = BinaryPrimitives.ReadUInt32LittleEndian(bytes[(position + HeaderBytes + (index * WordBytes))..]);
            }

            messages.Add(new(target, word & OpcodeMask, words, size));
        }

        return messages;
    }

    /// <summary>Delivers an event with integer arguments to an object.</summary>
    /// <param name="target">The object.</param>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="arguments">The integer arguments.</param>
    private static void Dispatch(WaylandObject target, int opcode, params int[] arguments)
    {
        var bytes = new byte[arguments.Length * WordBytes];
        for (var index = 0; index < arguments.Length; index++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(index * WordBytes), arguments[index]);
        }

        var reader = new WireReader(bytes);
        target.Dispatch(opcode, ref reader);
    }

    /// <summary>Creates a connection that records requests without a compositor.</summary>
    /// <returns>The connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>One request of the stream that a client sent.</summary>
    /// <param name="Target">The object that the request addresses.</param>
    /// <param name="Opcode">The request opcode.</param>
    /// <param name="Words">The argument words.</param>
    /// <param name="Size">The size of the request in bytes.</param>
    private readonly record struct Message(uint Target, uint Opcode, uint[] Words, int Size);
}
