// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Diagnostics;
using System.Net.Sockets;
using RPF.Wayland.Interop;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland;

/// <summary>Owns the compositor socket, the object table and the message pump for one client.</summary>
/// <remarks>Only the idle-wake signal is cross-thread. Event handlers must not pump the connection.</remarks>
internal sealed unsafe partial class WaylandConnection : IDisposable
{
    /// <summary>The id of the singleton display object.</summary>
    internal const uint DisplayId = 1;

    /// <summary>The first id the compositor allocates for server-created objects.</summary>
    internal const uint FirstServerId = 0xFF000000;

    /// <summary>The default socket name when WAYLAND_DISPLAY is unset.</summary>
    private const string DefaultSocketName = "wayland-0";

    /// <summary>The first id a client may allocate, after the display.</summary>
    private const uint FirstClientId = 2;

    /// <summary>The size of the message header in bytes.</summary>
    private const int HeaderSize = 8;

    /// <summary>The bit position of the size within the second header word.</summary>
    private const int SizeShift = 16;

    /// <summary>The mask for the opcode within the second header word.</summary>
    private const uint OpcodeMask = 0xFFFF;

    /// <summary>The receive buffer capacity, larger than the biggest message.</summary>
    private const int InputCapacity = 131_072;

    /// <summary>The size of a descriptor in bytes.</summary>
    private const int DescriptorSize = sizeof(int);

    /// <summary>The number of int fields (level and type) in a control message header after its length.</summary>
    private const int ControlHeaderInts = 2;

    /// <summary>The bytes reserved for the control message that passes one descriptor.</summary>
    private const int SendControlBytes = 32;

    /// <summary>The bytes reserved for control messages carrying received descriptors, enough for the 28 libwayland allows.</summary>
    private const int ReceiveControlBytes = 256;

    /// <summary>The longest time a blocking round trip waits for the compositor.</summary>
    private static readonly TimeSpan RoundtripTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Maps live object ids to their handlers.</summary>
    private readonly Dictionary<uint, WaylandObject> _objects = [];

    /// <summary>Holds received bytes not yet parsed into whole messages.</summary>
    private readonly byte[] _input = new byte[InputCapacity];

    /// <summary>Holds descriptors received but not yet claimed by an event.</summary>
    private readonly Queue<int> _descriptors = new();

    /// <summary>The connected stream socket.</summary>
    private readonly Socket _socket;

    /// <summary>The socket's descriptor.</summary>
    private readonly int _socketDescriptor;

    /// <summary>The display singleton, created on first use.</summary>
    private WlDisplay? _display;

    /// <summary>The next client object id.</summary>
    private uint _nextId = FirstClientId;

    /// <summary>The count of bytes in <see cref="_input"/>.</summary>
    private int _inputLength;

    /// <summary>Whether the connection has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="WaylandConnection"/> class over a connected socket.</summary>
    /// <param name="socket">The connected Unix stream socket.</param>
    internal WaylandConnection(Socket socket)
    {
        ArgumentNullException.ThrowIfNull(socket);
        _socket = socket;
        _socketDescriptor = checked((int)socket.Handle);
    }

    /// <summary>Gets the display singleton.</summary>
    internal WlDisplay Display => _display ??= Add<WlDisplay>(new(this));

    /// <summary>Gets or sets the serial of the latest keyboard or pointer event, which selection requests must quote.</summary>
    internal uint InputSerial { get; set; }

    /// <summary>Gets the buffer that collects outgoing requests.</summary>
    internal WireWriter Writer { get; } = new();

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        CloseIdleWait();
        while (_descriptors.Count > 0)
        {
            _ = LibC.Close(_descriptors.Dequeue());
        }

        _socket.Dispose();
    }

    /// <summary>Connects to the compositor named by the environment.</summary>
    /// <returns>The connected client.</returns>
    internal static WaylandConnection Connect()
    {
        var path = ResolveSocketPath(
            Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"),
            Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR"));
        return Connect(path);
    }

    /// <summary>Connects to a compositor socket.</summary>
    /// <param name="path">The socket path.</param>
    /// <returns>The connected client.</returns>
    internal static WaylandConnection Connect(string path)
    {
        Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            socket.Connect(new UnixDomainSocketEndPoint(path));
            return new(socket);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>Resolves the compositor socket path using libwayland's rules.</summary>
    /// <param name="displayName">The WAYLAND_DISPLAY value, or null.</param>
    /// <param name="runtimeDirectory">The XDG_RUNTIME_DIR value, or null.</param>
    /// <returns>The socket path.</returns>
    internal static string ResolveSocketPath(string? displayName, string? runtimeDirectory)
    {
        var name = string.IsNullOrEmpty(displayName) ? DefaultSocketName : displayName;
        if (name[0] == '/')
        {
            return name;
        }

        if (string.IsNullOrEmpty(runtimeDirectory) || runtimeDirectory[0] != '/')
        {
            throw new WaylandProtocolException("XDG_RUNTIME_DIR must be an absolute path to locate the compositor socket.");
        }

        return $"{runtimeDirectory}/{name}";
    }

    /// <summary>Allocates the next client object id.</summary>
    /// <returns>The id.</returns>
    internal uint AllocateId()
    {
        if (_nextId >= FirstServerId)
        {
            throw new WaylandProtocolException("The client object id space is exhausted.");
        }

        return _nextId++;
    }

    /// <summary>Adds a fully constructed object to the table so events reach it.</summary>
    /// <typeparam name="T">The object type.</typeparam>
    /// <param name="value">The object.</param>
    /// <returns>The same object.</returns>
    internal T Add<T>(T value)
        where T : WaylandObject
    {
        _objects[value.Id] = value;
        return value;
    }

    /// <summary>Removes an object after the compositor confirms its id is free.</summary>
    /// <param name="id">The deleted id.</param>
    internal void Unregister(uint id) => _objects.Remove(id);

    /// <summary>Claims the oldest received file descriptor.</summary>
    /// <returns>The descriptor, owned by the caller.</returns>
    internal int TakeDescriptor() => _descriptors.Count > 0
        ? _descriptors.Dequeue()
        : throw new WaylandProtocolException("The compositor sent an event without its file descriptor.");

    /// <summary>Sends buffered requests.</summary>
    internal void Flush() => Send(descriptor: -1);

    /// <summary>Sends buffered requests together with a file descriptor for the last request.</summary>
    /// <param name="descriptor">The descriptor to pass.</param>
    internal void FlushWithDescriptor(int descriptor) => Send(descriptor);

    /// <summary>Sends buffered requests, reads any events and dispatches them.</summary>
    /// <param name="timeoutMilliseconds">How long to wait for events: zero polls, minus one waits indefinitely.</param>
    /// <returns><see langword="true"/> when at least one event was dispatched.</returns>
    internal bool Pump(int timeoutMilliseconds)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Flush();
        return WaitReadable(timeoutMilliseconds) && Receive() && DispatchBuffered();
    }

    /// <summary>Blocks until the compositor has handled every request sent so far.</summary>
    internal void Roundtrip()
    {
        var done = false;
        var callback = Display.Sync();
        callback.Done = () => done = true;
        var start = Stopwatch.GetTimestamp();
        while (!done)
        {
            var remaining = RoundtripTimeout - Stopwatch.GetElapsedTime(start);
            if (remaining <= TimeSpan.Zero)
            {
                throw new WaylandProtocolException("The compositor did not answer a round trip in time.");
            }

            _ = Pump((int)remaining.TotalMilliseconds);
        }
    }

    /// <summary>Calculates the aligned size of the ancillary header in bytes.</summary>
    /// <returns>The offset of ancillary data within a control message.</returns>
    private static int ControlHeaderSize() => Align(sizeof(nuint) + (ControlHeaderInts * sizeof(int)), sizeof(nuint));

    /// <summary>Rounds a length up to a multiple of a power of two.</summary>
    /// <param name="value">The length.</param>
    /// <param name="alignment">The power-of-two alignment.</param>
    /// <returns>The aligned length.</returns>
    private static int Align(int value, int alignment) => (value + alignment - 1) & ~(alignment - 1);

    /// <summary>Gets the last native error number.</summary>
    /// <returns>The errno value.</returns>
    private static int LastError() => Marshal.GetLastPInvokeError();

    /// <summary>Writes an SCM_RIGHTS control message holding one descriptor.</summary>
    /// <param name="control">The control buffer, at least <see cref="SendControlBytes"/> long.</param>
    /// <param name="descriptor">The descriptor to pass.</param>
    /// <returns>The control data length to send.</returns>
    private static nuint WriteDescriptorControl(byte* control, int descriptor)
    {
        var headerSize = ControlHeaderSize();
        new Span<byte>(control, SendControlBytes).Clear();
        *(nuint*)control = (nuint)(headerSize + DescriptorSize);
        *(int*)(control + sizeof(nuint)) = LibC.SolSocket;
        *(int*)(control + sizeof(nuint) + sizeof(int)) = LibC.ScmRights;
        *(int*)(control + headerSize) = descriptor;
        return (nuint)(headerSize + Align(DescriptorSize, sizeof(nuint)));
    }

    /// <summary>Writes buffered requests, optionally passing a descriptor with the first byte sent.</summary>
    /// <param name="descriptor">The descriptor to pass, or minus one.</param>
    private void Send(int descriptor)
    {
        var pending = descriptor;
        while (Writer.Length > 0)
        {
            var sent = SendOnce(pending);
            if (sent >= 0)
            {
                pending = -1;
                Writer.Consume(sent);
                continue;
            }

            var error = LastError();
            if (error == LibC.Interrupted)
            {
                continue;
            }

            if (error != LibC.WouldBlock)
            {
                throw new WaylandProtocolException($"Sending to the compositor failed with errno {error}.");
            }

            WaitWritable();
        }
    }

    /// <summary>Makes one non-blocking send call.</summary>
    /// <param name="descriptor">The descriptor to attach, or minus one.</param>
    /// <returns>The bytes accepted, or minus one with errno set.</returns>
    private int SendOnce(int descriptor)
    {
        var data = Writer.Written;
        fixed (byte* bytes = data)
        {
            var vector = new IoVector { Base = (nint)bytes, Length = (nuint)data.Length };
            var message = new MessageHeader { Vectors = (nint)(&vector), VectorCount = 1 };
            var control = stackalloc byte[SendControlBytes];
            if (descriptor >= 0)
            {
                message.Control = (nint)control;
                message.ControlLength = WriteDescriptorControl(control, descriptor);
            }

            return (int)LibC.SendMessage(_socketDescriptor, &message, LibC.MsgNoSignal | LibC.MsgDontWait);
        }
    }

    /// <summary>Waits until the socket accepts more bytes.</summary>
    private void WaitWritable()
    {
        var poll = new PollDescriptor { Descriptor = _socketDescriptor, Events = LibC.PollOut };
        _ = LibC.Poll(&poll, 1, -1);
    }

    /// <summary>Waits until the socket has data to read.</summary>
    /// <param name="timeoutMilliseconds">The timeout in milliseconds, or minus one for no limit.</param>
    /// <returns><see langword="true"/> when data or a hang-up is pending.</returns>
    private bool WaitReadable(int timeoutMilliseconds)
    {
        var poll = new PollDescriptor { Descriptor = _socketDescriptor, Events = LibC.PollIn };
        return LibC.Poll(&poll, 1, timeoutMilliseconds) > 0;
    }

    /// <summary>Reads available bytes and descriptors into the input buffer.</summary>
    /// <returns><see langword="true"/> when bytes arrived.</returns>
    private bool Receive()
    {
        if (_inputLength == _input.Length)
        {
            throw new WaylandProtocolException("A Wayland message is larger than the receive buffer.");
        }

        var control = stackalloc byte[ReceiveControlBytes];
        fixed (byte* start = &_input[_inputLength])
        {
            var vector = new IoVector { Base = (nint)start, Length = (nuint)(_input.Length - _inputLength) };
            var message = new MessageHeader { Vectors = (nint)(&vector), VectorCount = 1, Control = (nint)control, ControlLength = ReceiveControlBytes };
            var count = ReceiveInterruptible(&message);
            if (count < 0)
            {
                return false;
            }

            _inputLength += count;
            CollectDescriptors(control, (int)message.ControlLength);
            return true;
        }
    }

    /// <summary>Calls recvmsg, retrying when interrupted.</summary>
    /// <param name="message">The message header to fill.</param>
    /// <returns>The bytes received, or minus one when no data is available.</returns>
    private int ReceiveInterruptible(MessageHeader* message)
    {
        while (true)
        {
            var count = LibC.ReceiveMessage(_socketDescriptor, message, LibC.MsgDontWait | LibC.MsgCmsgCloexec);
            if (count > 0)
            {
                return (int)count;
            }

            if (count == 0)
            {
                throw new WaylandProtocolException("The compositor closed the connection.");
            }

            var error = LastError();
            if (error == LibC.WouldBlock)
            {
                return -1;
            }

            if (error != LibC.Interrupted)
            {
                throw new WaylandProtocolException($"Receiving from the compositor failed with errno {error}.");
            }
        }
    }

    /// <summary>Queues descriptors carried by SCM_RIGHTS control messages.</summary>
    /// <param name="control">The control buffer.</param>
    /// <param name="length">The valid control bytes.</param>
    private void CollectDescriptors(byte* control, int length)
    {
        var headerSize = ControlHeaderSize();
        for (var offset = 0; offset + headerSize <= length;)
        {
            var size = (int)*(nuint*)(control + offset);
            if (size < headerSize)
            {
                break;
            }

            var level = *(int*)(control + offset + sizeof(nuint));
            var type = *(int*)(control + offset + sizeof(nuint) + sizeof(int));
            if (level == LibC.SolSocket && type == LibC.ScmRights)
            {
                for (var position = offset + headerSize; position + DescriptorSize <= offset + size; position += DescriptorSize)
                {
                    _descriptors.Enqueue(*(int*)(control + position));
                }
            }

            offset += Align(size, sizeof(nuint));
        }
    }

    /// <summary>Dispatches every complete message in the input buffer.</summary>
    /// <returns><see langword="true"/> when at least one message was dispatched.</returns>
    private bool DispatchBuffered()
    {
        var offset = 0;
        var any = false;
        while (_inputLength - offset >= HeaderSize)
        {
            var span = _input.AsSpan(offset, _inputLength - offset);
            var objectId = BinaryPrimitives.ReadUInt32LittleEndian(span);
            var word = BinaryPrimitives.ReadUInt32LittleEndian(span[sizeof(uint)..]);
            var size = (int)(word >> SizeShift);
            if (size < HeaderSize)
            {
                throw new WaylandProtocolException("The compositor sent a message shorter than its header.");
            }

            if (size > span.Length)
            {
                break;
            }

            var reader = new WireReader(span[HeaderSize..size]);
            offset += size;
            any = true;
            if (_objects.TryGetValue(objectId, out var target))
            {
                target.Dispatch((int)(word & OpcodeMask), ref reader);
            }
        }

        if (offset > 0)
        {
            Buffer.BlockCopy(_input, offset, _input, 0, _inputLength - offset);
            _inputLength -= offset;
        }

        return any;
    }
}
