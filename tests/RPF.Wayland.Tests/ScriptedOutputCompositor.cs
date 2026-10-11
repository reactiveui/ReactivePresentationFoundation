// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>A small in-process compositor that advertises the globals it is given, lets a window open, records the requests it gets and sends the events a test asks for.</summary>
internal sealed class ScriptedOutputCompositor : IDisposable
{
    /// <summary>The registry name of wl_compositor.</summary>
    internal const uint CompositorGlobal = 1;

    /// <summary>The registry name of wl_shm.</summary>
    internal const uint ShmGlobal = 2;

    /// <summary>The registry name of xdg_wm_base.</summary>
    internal const uint ShellGlobal = 3;

    /// <summary>The version of the globals the window needs.</summary>
    internal const uint BaseVersion = 6;

    /// <summary>The socket timeout in milliseconds.</summary>
    private const int SocketTimeoutMilliseconds = 15_000;

    /// <summary>The server stop timeout in seconds.</summary>
    private const int StopTimeoutSeconds = 2;

    /// <summary>The size of a wire header.</summary>
    private const int HeaderSize = 8;

    /// <summary>The size of a wire word.</summary>
    private const int WordSize = 4;

    /// <summary>The largest message accepted.</summary>
    private const int MaximumMessageSize = 65_535;

    /// <summary>The shift of the size in a wire header.</summary>
    private const int SizeShift = 16;

    /// <summary>The mask of the opcode in a wire header.</summary>
    private const uint OpcodeMask = 0xFFFF;

    /// <summary>The id of wl_display.</summary>
    private const uint DisplayId = 1;

    /// <summary>The refresh rate that mode events carry, in millihertz.</summary>
    private const int Refresh = 60_000;

    /// <summary>The flag of the mode event that marks the current mode.</summary>
    private const int CurrentModeFlag = 1;

    /// <summary>The physical size that geometry events carry, in millimeters.</summary>
    private const int PhysicalSize = 500;

    /// <summary>The opcode of wl_output.geometry.</summary>
    private const int GeometryEvent = 0;

    /// <summary>The opcode of wl_output.mode.</summary>
    private const int ModeEvent = 1;

    /// <summary>The opcode of wl_output.done.</summary>
    private const int DoneEvent = 2;

    /// <summary>The opcode of wl_output.scale.</summary>
    private const int ScaleEvent = 3;

    /// <summary>The opcode of zxdg_output_v1.logical_position.</summary>
    private const int LogicalPositionEvent = 0;

    /// <summary>The opcode of zxdg_output_v1.logical_size.</summary>
    private const int LogicalSizeEvent = 1;

    /// <summary>The opcode of wl_compositor.create_surface.</summary>
    private const int CreateSurfaceRequest = 0;

    /// <summary>The opcode of xdg_wm_base.get_xdg_surface.</summary>
    private const int GetXdgSurfaceRequest = 2;

    /// <summary>The opcode of wl_surface.commit.</summary>
    private const int CommitRequest = 6;

    /// <summary>The listening socket.</summary>
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    /// <summary>Protects the output and the recorded requests.</summary>
    private readonly Lock _gate = new();

    /// <summary>The globals that the registry announces first.</summary>
    private readonly List<(uint Name, string Interface, uint Version)> _globals;

    /// <summary>The object id each bound global got, by registry name.</summary>
    private readonly Dictionary<uint, uint> _bound = [];

    /// <summary>The requests the client sent: the target, the opcode and the first two words.</summary>
    private readonly List<(uint Target, int Opcode, uint First, uint Second)> _requests = [];

    /// <summary>The server side socket.</summary>
    private Socket? _peer;

    /// <summary>The server loop.</summary>
    private Task? _worker;

    /// <summary>The registry object id.</summary>
    private uint _registry;

    /// <summary>The surface object id of the window.</summary>
    private uint _surface;

    /// <summary>The xdg surface object id of the window.</summary>
    private uint _xdgSurface;

    /// <summary>Initializes a new instance of the <see cref="ScriptedOutputCompositor"/> class.</summary>
    /// <param name="globals">The globals the registry announces besides the ones a window needs.</param>
    internal ScriptedOutputCompositor(params (uint Name, string Interface, uint Version)[] globals)
    {
        _globals =
        [
            (CompositorGlobal, "wl_compositor", BaseVersion),
            (ShmGlobal, "wl_shm", 1),
            (ShellGlobal, "xdg_wm_base", BaseVersion),
            .. globals,
        ];
        _listener.Start();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _peer?.Dispose();
        _listener.Dispose();
        _ = _worker?.Wait(TimeSpan.FromSeconds(StopTimeoutSeconds));
    }

    /// <summary>Connects a client and starts the server.</summary>
    /// <returns>The connected client socket.</returns>
    internal Socket Connect()
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Connect(_listener.LocalEndpoint);
        _peer = _listener.AcceptSocket();
        _peer.ReceiveTimeout = SocketTimeoutMilliseconds;
        _peer.SendTimeout = SocketTimeoutMilliseconds;
        _worker = Task.Run(Serve);
        return socket;
    }

    /// <summary>Gets the object id the client gave a global.</summary>
    /// <param name="name">The registry name.</param>
    /// <returns>The object id, or zero when the client did not bind the global.</returns>
    internal uint BoundId(uint name)
    {
        lock (_gate)
        {
            return _bound.GetValueOrDefault(name);
        }
    }

    /// <summary>Gets the first word of every request of a kind.</summary>
    /// <param name="target">The object the requests went to.</param>
    /// <param name="opcode">The request opcode.</param>
    /// <returns>The first word of each matching request, in the order they arrived; the id a request created, for a request that creates an object.</returns>
    internal uint[] FirstWords(uint target, int opcode)
    {
        lock (_gate)
        {
            List<uint> words = [];
            foreach (var request in _requests)
            {
                if (request.Target == target && request.Opcode == opcode)
                {
                    words.Add(request.First);
                }
            }

            return [.. words];
        }
    }

    /// <summary>Gets the second word of every request of a kind.</summary>
    /// <param name="target">The object the requests went to.</param>
    /// <param name="opcode">The request opcode.</param>
    /// <returns>The second word of each matching request, in the order they arrived.</returns>
    internal uint[] SecondWords(uint target, int opcode)
    {
        lock (_gate)
        {
            List<uint> words = [];
            foreach (var request in _requests)
            {
                if (request.Target == target && request.Opcode == opcode)
                {
                    words.Add(request.Second);
                }
            }

            return [.. words];
        }
    }

    /// <summary>Counts the requests of a kind.</summary>
    /// <param name="target">The object the requests went to.</param>
    /// <param name="opcode">The request opcode.</param>
    /// <returns>The number of requests.</returns>
    internal int Count(uint target, int opcode) => FirstWords(target, opcode).Length;

    /// <summary>Announces a global after the start.</summary>
    /// <param name="name">The registry name.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="version">The version.</param>
    internal void SendGlobal(uint name, string interfaceName, uint version)
    {
        var writer = new WireWriter();
        writer.Begin(_registry, 0);
        writer.WriteUInt(name);
        writer.WriteString(interfaceName);
        writer.WriteUInt(version);
        writer.End();
        SendBytes(writer.Written.ToArray());
    }

    /// <summary>Withdraws a global.</summary>
    /// <param name="name">The registry name.</param>
    internal void RemoveGlobal(uint name) => Send(_registry, 1, name);

    /// <summary>Sends the events of an output: its position, its current mode, its scale, and the end of the group.</summary>
    /// <param name="output">The object id of the output.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The mode width in pixels.</param>
    /// <param name="height">The mode height in pixels.</param>
    /// <param name="scale">The integer scale.</param>
    internal void SendOutput(uint output, int x, int y, int width, int height, int scale)
    {
        var writer = new WireWriter();
        writer.Begin(output, GeometryEvent);
        writer.WriteInt(x);
        writer.WriteInt(y);
        writer.WriteInt(PhysicalSize);
        writer.WriteInt(PhysicalSize);
        writer.WriteInt(0);
        writer.WriteString("Make");
        writer.WriteString("Model");
        writer.WriteInt(0);
        writer.End();
        SendBytes(writer.Written.ToArray());
        Send(output, ModeEvent, CurrentModeFlag, (uint)width, (uint)height, Refresh);
        Send(output, ScaleEvent, (uint)scale);
        Send(output, DoneEvent);
    }

    /// <summary>Ends a group of changes to an output.</summary>
    /// <param name="output">The object id of the output.</param>
    internal void SendDone(uint output) => Send(output, DoneEvent);

    /// <summary>Sends the logical position and size of an output.</summary>
    /// <param name="xdgOutput">The object id of the xdg_output.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width in logical units.</param>
    /// <param name="height">The height in logical units.</param>
    internal void SendLogicalGeometry(uint xdgOutput, int x, int y, int width, int height)
    {
        Send(xdgOutput, LogicalPositionEvent, (uint)x, (uint)y);
        Send(xdgOutput, LogicalSizeEvent, (uint)width, (uint)height);
    }

    /// <summary>Sends an event made of words.</summary>
    /// <param name="target">The object id.</param>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="words">The arguments.</param>
    internal void Send(uint target, int opcode, params uint[] words)
    {
        var writer = new WireWriter();
        writer.Begin(target, opcode);
        foreach (var word in words)
        {
            writer.WriteUInt(word);
        }

        writer.End();
        SendBytes(writer.Written.ToArray());
    }

    /// <summary>Reads a word of a request body.</summary>
    /// <param name="bytes">The body.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The word, or zero past the end.</returns>
    private static uint Word(byte[] bytes, int offset) => offset + WordSize <= bytes.Length ? BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset)) : 0;

    /// <summary>Reads requests until the connection closes.</summary>
    private void Serve()
    {
        try
        {
            using var stream = new NetworkStream(_peer!, ownsSocket: false);
            var header = new byte[HeaderSize];
            while (true)
            {
                stream.ReadExactly(header);
                var target = BinaryPrimitives.ReadUInt32LittleEndian(header);
                var word = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(WordSize));
                var size = (int)(word >> SizeShift);
                if (size is < HeaderSize or > MaximumMessageSize)
                {
                    throw new InvalidDataException("Invalid Wayland request size.");
                }

                var body = new byte[size - HeaderSize];
                stream.ReadExactly(body);
                Process(target, (int)(word & OpcodeMask), body);
            }
        }
        catch (Exception error) when (error is EndOfStreamException or IOException or ObjectDisposedException or SocketException)
        {
            // The client or the fixture closed the socket.
        }
    }

    /// <summary>Handles a request of the client.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="opcode">The request opcode.</param>
    /// <param name="body">The arguments.</param>
    private void Process(uint target, int opcode, byte[] body)
    {
        if (target == DisplayId && opcode == 1)
        {
            _registry = Word(body, 0);
            foreach (var global in _globals)
            {
                SendGlobal(global.Name, global.Interface, global.Version);
            }

            return;
        }

        if (target == DisplayId && opcode == 0)
        {
            Send(Word(body, 0), 0, 0);
            return;
        }

        lock (_gate)
        {
            if (target == _registry && opcode == 0)
            {
                _bound[Word(body, 0)] = Word(body, body.Length - WordSize);
                return;
            }

            _requests.Add((target, opcode, Word(body, 0), Word(body, WordSize)));
        }

        AnswerWindowRequest(target, opcode, body);
    }

    /// <summary>Answers the requests that open a window: the surface commit gets the first configure.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="opcode">The request opcode.</param>
    /// <param name="body">The arguments.</param>
    private void AnswerWindowRequest(uint target, int opcode, byte[] body)
    {
        if (target == BoundId(CompositorGlobal) && opcode == CreateSurfaceRequest)
        {
            _surface = Word(body, 0);
        }
        else if (target == BoundId(ShellGlobal) && opcode == GetXdgSurfaceRequest)
        {
            _xdgSurface = Word(body, 0);
        }
        else if (target == _surface && opcode == CommitRequest)
        {
            Send(_xdgSurface, 0, 1);
        }
    }

    /// <summary>Sends all bytes of an event.</summary>
    /// <param name="bytes">The message.</param>
    private void SendBytes(byte[] bytes)
    {
        lock (_gate)
        {
            var offset = 0;
            while (offset < bytes.Length)
            {
                offset += _peer!.Send(bytes, offset, bytes.Length - offset, SocketFlags.None);
            }
        }
    }
}
