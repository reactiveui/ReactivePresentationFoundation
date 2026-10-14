// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace NativeMediaProbe;

/// <summary>Loads an explicitly supplied real native library and uses the owned public C ABI independently.</summary>
internal sealed unsafe class NativeApi
{
    /// <summary>The native diagnostic buffer capacity.</summary>
    internal const int MessageCapacity = 512;

    /// <summary>The header ABI version.</summary>
    private const uint AbiVersion = 1;

    /// <summary>Matches the legacy probe's strict UTF-8 diagnostic decoding rather than replacing invalid bytes.</summary>
    internal static readonly UTF8Encoding Utf8 = new(false, true);

    /// <summary>The independently retained library module.</summary>
    private readonly nint _library;

    /// <summary>The capability query.</summary>
    private readonly delegate* unmanaged[Cdecl]<CapabilitiesPacket*, uint> _capabilities;

    /// <summary>The owner-thread creation entry point.</summary>
    private readonly delegate* unmanaged[Cdecl]<CreatePacket*, ulong*, uint> _create;

    /// <summary>The owner-thread source-open entry point.</summary>
    private readonly delegate* unmanaged[Cdecl]<ulong, OpenPacket*, uint> _open;

    /// <summary>The owner-thread command entry point.</summary>
    private readonly delegate* unmanaged[Cdecl]<ulong, CommandPacket*, uint> _command;

    /// <summary>The owner-thread state entry point.</summary>
    private readonly delegate* unmanaged[Cdecl]<ulong, StatePacket*, uint> _state;

    /// <summary>The owner-thread event entry point.</summary>
    private readonly delegate* unmanaged[Cdecl]<ulong, EventPacket*, uint> _event;

    /// <summary>The owner-thread independent-image acquisition entry point.</summary>
    private readonly delegate* unmanaged[Cdecl]<ulong, FramePacket*, uint> _frame;

    /// <summary>The cross-thread independent-image release entry point.</summary>
    private readonly delegate* unmanaged[Cdecl]<ulong, ulong, uint> _releaseFrame;

    /// <summary>The cross-thread cancellation entry point.</summary>
    private readonly delegate* unmanaged[Cdecl]<ulong, uint> _cancel;

    /// <summary>The cross-thread session release entry point.</summary>
    private readonly delegate* unmanaged[Cdecl]<ulong, uint> _release;

    /// <summary>Initializes a new instance of the <see cref="NativeApi"/> class.</summary>
    /// <param name="path">The actual old or new native library supplied by the caller.</param>
    internal NativeApi(string path)
    {
        ProbeSupport.Require(BitConverter.IsLittleEndian && IntPtr.Size == 8, "The published ABI requires little-endian 64-bit desktop execution.");
        CheckLayout();
        LibraryPath = Path.GetFullPath(path);
        using (var input = File.OpenRead(LibraryPath))
        {
            LibrarySha256 = Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
        }

        _library = NativeLibrary.Load(LibraryPath);
        try
        {
            _capabilities = (delegate* unmanaged[Cdecl]<CapabilitiesPacket*, uint>)Export("capabilities");
            _create = (delegate* unmanaged[Cdecl]<CreatePacket*, ulong*, uint>)Export("create");
            _open = (delegate* unmanaged[Cdecl]<ulong, OpenPacket*, uint>)Export("open");
            _command = (delegate* unmanaged[Cdecl]<ulong, CommandPacket*, uint>)Export("command");
            _state = (delegate* unmanaged[Cdecl]<ulong, StatePacket*, uint>)Export("state");
            _event = (delegate* unmanaged[Cdecl]<ulong, EventPacket*, uint>)Export("poll_event");
            _frame = (delegate* unmanaged[Cdecl]<ulong, FramePacket*, uint>)Export("acquire_frame");
            _releaseFrame = (delegate* unmanaged[Cdecl]<ulong, ulong, uint>)Export("release_frame");
            _cancel = (delegate* unmanaged[Cdecl]<ulong, uint>)Export("cancel");
            _release = (delegate* unmanaged[Cdecl]<ulong, uint>)Export("release");
        }
        catch
        {
            NativeLibrary.Free(_library);
            throw;
        }
    }

    /// <summary>Gets the exact explicit library input.</summary>
    internal string LibraryPath { get; }

    /// <summary>Gets its independently computed byte hash.</summary>
    internal string LibrarySha256 { get; }

    /// <summary>Queries and validates the real native capability output.</summary>
    /// <returns>The actual version and dependency fields.</returns>
    internal CapabilitiesPacket Capabilities()
    {
        var packet = Packet<CapabilitiesPacket>();
        Success(_capabilities(&packet), "capabilities");
        ValidateHeader(packet.ByteSize, packet.Version, sizeof(CapabilitiesPacket));
        ProbeSupport.Require(packet.Reserved == 0, "Native capabilities reserved field was nonzero.");
        return packet;
    }

    /// <summary>Creates an actual owner-thread session with explicit bounded budgets.</summary>
    /// <param name="bytes">The retained-video budget.</param>
    /// <param name="decodeThreads">The actual decoder thread option.</param>
    /// <returns>The real session handle.</returns>
    internal ulong Create(ulong bytes = 16 * 1024 * 1024, uint decodeThreads = 1)
    {
        const uint VideoFrames = 3;
        const uint AudioMilliseconds = 250;
        var packet = Packet<CreatePacket>();
        packet.VideoBytes = bytes;
        packet.VideoFrames = VideoFrames;
        packet.AudioMilliseconds = AudioMilliseconds;
        packet.DecodeThreads = decodeThreads;
        Success(CreateNative(packet, out var handle), "create");
        ProbeSupport.Require(handle != 0, "Native create returned a null session.");
        return handle;
    }

    /// <summary>Reads the actual pointer-written scalar at the unmanaged output boundary.</summary>
    /// <param name="packet">The exact create request.</param>
    /// <param name="handle">The real scalar bytes written by the native function.</param>
    /// <returns>The unaltered native status.</returns>
    private uint CreateNative(CreatePacket packet, out ulong handle)
    {
        ulong output = 0;
        var status = _create(&packet, &output);
        handle = Unsafe.Read<ulong>(&output);
        return status;
    }

    /// <summary>Opens genuine input bytes; the UTF-8 buffer remains pinned through the synchronous ABI call.</summary>
    /// <param name="handle">The actual session.</param>
    /// <param name="path">The actual fixture.</param>
    /// <param name="generation">The requested source generation.</param>
    /// <param name="desired">The requested paused or playing state.</param>
    internal void Open(ulong handle, string path, ulong generation = 1, uint desired = 4)
    {
        var bytes = Utf8.GetBytes(Path.GetFullPath(path));
        fixed (byte* source = bytes)
        {
            var packet = Packet<OpenPacket>();
            packet.Generation = generation;
            packet.Source = (nint)source;
            packet.SourceLength = checked((ulong)bytes.Length);
            packet.Desired = desired;
            packet.Scrubbing = 1;
            packet.Rate = 1;
            packet.Volume = 0.5;
            Success(_open(handle, &packet), "open");
        }
    }

    /// <summary>Submits a real versioned command and preserves its native status for Busy/Stale/Invalid checks.</summary>
    /// <param name="handle">The session.</param>
    /// <param name="serial">The serial.</param>
    /// <param name="kind">The public command kind.</param>
    /// <param name="generation">The source generation.</param>
    /// <param name="position">The native tick position.</param>
    /// <param name="value">The native command value.</param>
    /// <returns>The unaltered native status.</returns>
    internal uint Command(ulong handle, ulong serial, uint kind, ulong generation = 1, long position = 0, double value = 0)
    {
        var packet = Packet<CommandPacket>();
        packet.Generation = generation;
        packet.Serial = serial;
        packet.Kind = kind;
        packet.Position = position;
        packet.Value = value;
        return _command(handle, &packet);
    }

    /// <summary>Reads the raw state status, including genuine wrong-thread rejection.</summary>
    /// <param name="handle">The session.</param>
    /// <returns>The actual status.</returns>
    internal uint StateStatus(ulong handle)
    {
        var packet = Packet<StatePacket>();
        return _state(handle, &packet);
    }

    /// <summary>Reads an actual owner-thread snapshot.</summary>
    /// <param name="handle">The session.</param>
    /// <returns>The real native state.</returns>
    internal StatePacket State(ulong handle)
    {
        var packet = Packet<StatePacket>();
        Success(_state(handle, &packet), "state");
        ValidateHeader(packet.ByteSize, packet.Version, sizeof(StatePacket));
        ProbeSupport.Require(packet.Reserved == 0, "Native state reserved field was nonzero.");
        return packet;
    }

    /// <summary>Polls one genuine bounded native event.</summary>
    /// <param name="handle">The session.</param>
    /// <returns>The actual event, or null only for Empty.</returns>
    internal EventPacket? Event(ulong handle)
    {
        var packet = Packet<EventPacket>();
        var status = _event(handle, &packet);
        ProbeSupport.Require(status is 0 or 1, $"Unexpected poll_event status {status}.");
        if (status != 0)
        {
            return null;
        }

        ValidateHeader(packet.ByteSize, packet.Version, sizeof(EventPacket));
        ProbeSupport.Require(packet.Reserved == 0 && packet.MessageLength <= MessageCapacity, "Malformed native event output.");
        return packet;
    }

    /// <summary>Waits for a genuine expected event with a bounded deadline and surfaced native errors.</summary>
    /// <param name="handle">The session.</param>
    /// <param name="predicate">The expected actual event.</param>
    /// <param name="seconds">The maximum elapsed time.</param>
    /// <returns>The actual matching event.</returns>
    internal EventPacket Wait(ulong handle, Func<EventPacket, bool> predicate, double seconds = 4)
    {
        var deadline = ProbeSupport.Now + seconds;
        while (ProbeSupport.Now < deadline)
        {
            if (Event(handle) is { } observed)
            {
                if (predicate(observed))
                {
                    return observed;
                }

                ProbeSupport.Require(observed.Kind != 3, observed.Text);
            }

            Thread.Sleep(ProbeSupport.PollMilliseconds);
        }

        throw new TimeoutException("Timed out waiting for media event.");
    }

    /// <summary>Acquires independent genuine unmanaged pixels, preserving Empty and Busy as unavailable.</summary>
    /// <param name="handle">The session.</param>
    /// <returns>An independent actual frame or null.</returns>
    internal NativeFrame? Frame(ulong handle)
    {
        var packet = Packet<FramePacket>();
        var status = _frame(handle, &packet);
        ProbeSupport.Require(status is 0 or 1 or 2, $"Unexpected acquire_frame status {status}.");
        if (status != 0)
        {
            return null;
        }

        try
        {
            ValidateHeader(packet.ByteSize, packet.Version, sizeof(FramePacket));
            ProbeSupport.Require(packet.Session == handle && packet.Lease != 0 && packet.Pixels != 0, "Native lease identity/pointer is invalid.");
            ProbeSupport.Require(packet.PixelFormat == 1 && (packet.ColorFlags & 1) != 0, "Native frame is not the public RGBA SDR format.");
            ProbeSupport.Require(packet.Width != 0 && packet.Height != 0 && packet.Stride >= checked((ulong)packet.Width * 4), "Native lease dimensions are invalid.");
            ProbeSupport.Require(packet.ByteLength >= checked(packet.Stride * packet.Height) && packet.ByteLength <= int.MaxValue, "Native lease does not expose a bounded full image.");
            return new(this, packet);
        }
        catch
        {
            Success(_releaseFrame(handle, packet.Lease), "release malformed frame");
            throw;
        }
    }

    /// <summary>Waits for a real decoded independent frame.</summary>
    /// <param name="handle">The session.</param>
    /// <param name="seconds">The bounded deadline.</param>
    /// <returns>The genuine independent lease.</returns>
    internal NativeFrame WaitFrame(ulong handle, double seconds = 4)
    {
        var deadline = ProbeSupport.Now + seconds;
        while (ProbeSupport.Now < deadline)
        {
            if (Frame(handle) is { } frame)
            {
                return frame;
            }

            Thread.Sleep(ProbeSupport.PollMilliseconds);
        }

        throw new TimeoutException("Timed out waiting for decoded video frame.");
    }

    /// <summary>Calls genuine cross-thread cancellation.</summary>
    /// <param name="handle">The session.</param>
    /// <returns>The raw native status.</returns>
    internal uint Cancel(ulong handle) => _cancel(handle);

    /// <summary>Calls genuine cross-thread session release.</summary>
    /// <param name="handle">The session.</param>
    /// <returns>The raw native status.</returns>
    internal uint Release(ulong handle) => _release(handle);

    /// <summary>Calls genuine independent lease release, including deliberate stale-owner probes.</summary>
    /// <param name="handle">The recorded owner session.</param>
    /// <param name="lease">The independent lease identity.</param>
    /// <returns>The raw native status.</returns>
    internal uint ReleaseFrame(ulong handle, ulong lease) => _releaseFrame(handle, lease);

    /// <summary>Checks genuine success without replacing any native status.</summary>
    /// <param name="status">The actual return code.</param>
    /// <param name="operation">The actual operation.</param>
    internal static void Success(uint status, string operation) => ProbeSupport.Require(status == 0, $"Native {operation} returned {status}.");

    /// <summary>Initializes the exact public header with all other fields zero.</summary>
    /// <typeparam name="T">The unmanaged ABI packet.</typeparam>
    /// <returns>The initialized actual packet.</returns>
    private static T Packet<T>() where T : unmanaged
    {
        var packet = default(T);
        var header = (uint*)&packet;
        header[0] = checked((uint)sizeof(T));
        header[1] = AbiVersion;
        return packet;
    }

    /// <summary>Validates real native output metadata before reading its payload.</summary>
    /// <param name="size">The native byte size.</param>
    /// <param name="version">The native ABI version.</param>
    /// <param name="expected">The independent managed storage size.</param>
    private static void ValidateHeader(uint size, uint version, int expected) => ProbeSupport.Require(size == expected && version == AbiVersion, "Native output header does not match ABI 1.");

    /// <summary>Resolves only the actual supplied module's public export.</summary>
    /// <param name="name">The public suffix.</param>
    /// <returns>The actual entry-point address.</returns>
    private nint Export(string name) => NativeLibrary.GetExport(_library, $"rpf_media_{name}");

    /// <summary>Checks the documented native desktop sizes and pointer/fixed-buffer offsets.</summary>
    private static void CheckLayout()
    {
        ProbeSupport.Require(sizeof(CapabilitiesPacket) == 40 && sizeof(CreatePacket) == 32 && sizeof(OpenPacket) == 72, "Capability/create/open C ABI layout mismatch.");
        ProbeSupport.Require(sizeof(CommandPacket) == 64 && sizeof(StatePacket) == 112 && sizeof(EventPacket) == 560 && sizeof(FramePacket) == 96, "Command/state/event/frame C ABI layout mismatch.");
        ProbeSupport.Require(Marshal.OffsetOf<OpenPacket>(nameof(OpenPacket.Source)) == 16 && Marshal.OffsetOf<OpenPacket>(nameof(OpenPacket.Rate)) == 40, "Open pointer/double ABI offsets mismatch.");
        ProbeSupport.Require(Marshal.OffsetOf<EventPacket>(nameof(EventPacket.Message)) == 48 && Marshal.OffsetOf<FramePacket>(nameof(FramePacket.Pixels)) == 88, "Event tail/frame pointer ABI offsets mismatch.");
    }
}

/// <summary>Owns only one actual independently acquired native lease, not its released session.</summary>
internal sealed unsafe class NativeFrame : IDisposable
{
    /// <summary>The genuine native module kept reachable while its lease exists.</summary>
    private readonly NativeApi _native;

    /// <summary>Whether this independent wrapper has released its lease.</summary>
    private bool _released;

    /// <summary>Initializes a new instance of the <see cref="NativeFrame"/> class.</summary>
    /// <param name="native">The genuine native API.</param>
    /// <param name="packet">The actual acquired descriptor.</param>
    internal NativeFrame(NativeApi native, FramePacket packet)
    {
        _native = native;
        Info = packet;
    }

    /// <summary>Gets the immutable descriptor returned by the actual native library.</summary>
    internal FramePacket Info { get; }

    /// <summary>Gets genuine unmanaged bytes only while the independent lease is held.</summary>
    internal ReadOnlySpan<byte> Pixels
    {
        get
        {
            ObjectDisposedException.ThrowIf(_released, this);
            return new((void*)Info.Pixels, checked((int)Info.ByteLength));
        }
    }

    /// <summary>Releases this independent lease once, even after its original session was released.</summary>
    public void Dispose()
    {
        if (_released)
        {
            return;
        }

        NativeApi.Success(_native.ReleaseFrame(Info.Session, Info.Lease), "release_frame");
        _released = true;
    }
}
