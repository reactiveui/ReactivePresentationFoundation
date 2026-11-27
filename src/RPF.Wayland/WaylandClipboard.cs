// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using RPF.Wayland.Interop;
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Copies and pastes through the core wl_data_device protocol, which GUI clients can use without compositor extensions.</summary>
internal sealed unsafe class WaylandClipboard
{
    /// <summary>The longest time a paste waits for the source to finish writing, in milliseconds.</summary>
    private const int TransferTimeoutMilliseconds = 3000;

    /// <summary>The milliseconds one poll waits for pipe data.</summary>
    private const int PollSliceMilliseconds = 20;

    /// <summary>The size of the buffer used to read from a pipe.</summary>
    private const int ReadChunk = 16 * 1024;

    /// <summary>The number of descriptors in a pipe.</summary>
    private const int PipeEnds = 2;

    /// <summary>The client that owns the connection.</summary>
    private readonly WaylandClient _client;

    /// <summary>The manager global.</summary>
    private readonly WlDataDeviceManager _manager;

    /// <summary>The seat's data device.</summary>
    private readonly WlDataDevice _device;

    /// <summary>The records this client last published, so pasting into the same process loses nothing.</summary>
    private List<(string Name, byte[] Data)>? _published;

    /// <summary>The source currently owning the selection.</summary>
    private WlDataSource? _source;

    /// <summary>The bytes to serve for each MIME type of the published source.</summary>
    private Dictionary<string, byte[]> _payloads = [];

    /// <summary>Whether the associated seat has been retired.</summary>
    private bool _retired;

    /// <summary>Initializes a new instance of the <see cref="WaylandClipboard"/> class.</summary>
    /// <param name="client">The client, which must have bound a seat.</param>
    /// <param name="manager">The manager global.</param>
    /// <param name="device">The seat's data device.</param>
    private WaylandClipboard(WaylandClient client, WlDataDeviceManager manager, WlDataDevice device)
    {
        _client = client;
        _manager = manager;
        _device = device;
    }

    /// <summary>Creates the clipboard when the compositor offers a data device manager and a seat.</summary>
    /// <param name="client">The client.</param>
    /// <returns>The clipboard, or null when unavailable.</returns>
    internal static WaylandClipboard? TryCreate(WaylandClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        if (client.Seat is not { } seat || client.GetClipboardManager() is not { } manager)
        {
            return null;
        }

        var device = manager.GetDataDevice(seat);
        client.Connection.Roundtrip();
        return new(client, manager, device);
    }

    /// <summary>Reads everything from a pipe until it closes or the deadline passes.</summary>
    /// <param name="descriptor">The pipe's read end.</param>
    /// <returns>The bytes, or null on timeout or when the data exceeds the limit.</returns>
    internal static byte[]? ReadAll(int descriptor)
    {
        using MemoryStream bytes = new();
        var chunk = new byte[ReadChunk];
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < TransferTimeoutMilliseconds)
        {
            var poll = new PollDescriptor { Descriptor = descriptor, Events = LibC.PollIn };
            if (LibC.Poll(&poll, 1, PollSliceMilliseconds) <= 0)
            {
                continue;
            }

            nint count;
            fixed (byte* buffer = chunk)
            {
                count = LibC.Read(descriptor, buffer, ReadChunk);
            }

            if (count == 0)
            {
                return bytes.ToArray();
            }

            if (count < 0 || bytes.Length + count > ClipboardPacket.MaximumBytes)
            {
                return null;
            }

            bytes.Write(chunk, 0, (int)count);
        }

        return null;
    }

    /// <summary>Retires the seat's clipboard channel without pumping the connection.</summary>
    internal void Retire()
    {
        if (_retired)
        {
            return;
        }

        _retired = true;
        RetirePrevious();
        _published = null;
        _payloads = [];
        _device.Release(_client.BoundVersion(WaylandClient.DataDeviceManagerInterface));
    }

    /// <summary>Publishes records as the clipboard contents.</summary>
    /// <param name="records">The format names and data.</param>
    /// <returns><see langword="true"/> when published; false when no input event has given the client the right to.</returns>
    internal bool Set(List<(string Name, byte[] Data)> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        _ = _client.Pump();
        if (_retired)
        {
            return false;
        }

        var serial = _client.Connection.InputSerial;
        if (serial == 0 || records.Count > ClipboardPacket.MaximumFormats)
        {
            return false;
        }

        var payloads = BuildPayloads(records);
        var source = _manager.CreateDataSource();
        foreach (var mime in payloads.Keys)
        {
            source.Offer(mime);
        }

        source.SendRequested = ServeTransfer;
        source.Cancelled = () => Retire(source);
        _device.SetSelection(source, serial);
        _client.Connection.Flush();
        RetirePrevious();
        _source = source;
        _payloads = payloads;
        _published = records;
        return true;
    }

    /// <summary>Reads the clipboard contents.</summary>
    /// <returns>The records, or null when the clipboard is empty or unreadable.</returns>
    internal List<(string Name, byte[] Data)>? Get()
    {
        _ = _client.Pump();
        if (_retired)
        {
            return null;
        }

        if (_published is not null)
        {
            return _published;
        }

        var offer = _device.Selection;
        return offer is null ? null : ReadOffer(offer);
    }

    /// <summary>Empties the clipboard.</summary>
    /// <returns><see langword="true"/> when cleared; false when no input event has given the client the right to.</returns>
    internal bool Clear()
    {
        _ = _client.Pump();
        if (_retired)
        {
            return false;
        }

        var serial = _client.Connection.InputSerial;
        if (serial == 0)
        {
            return false;
        }

        _device.SetSelection(null, serial);
        _client.Connection.Flush();
        RetirePrevious();
        _published = null;
        return true;
    }

    /// <summary>Builds the bytes served for each MIME type, including the private packet.</summary>
    /// <param name="records">The format names and data.</param>
    /// <returns>The payloads by MIME type.</returns>
    private static Dictionary<string, byte[]> BuildPayloads(List<(string Name, byte[] Data)> records)
    {
        Dictionary<string, byte[]> payloads = new() { [ClipboardMimeMap.PrivatePacketMime] = ClipboardPacket.Encode(records) };
        foreach (var (name, data) in records)
        {
            foreach (var mime in ClipboardMimeMap.ExternalMimes(name, data))
            {
                _ = payloads.TryAdd(mime, ClipboardMimeMap.ExternalPayload(name, mime, data));
            }
        }

        return payloads;
    }

    /// <summary>Writes all bytes to a descriptor and closes it.</summary>
    /// <param name="descriptor">The pipe's write end.</param>
    /// <param name="data">The bytes.</param>
    private static void WriteAll(int descriptor, byte[] data)
    {
        try
        {
            fixed (byte* start = data)
            {
                for (var written = 0; written < data.Length;)
                {
                    var count = LibC.Write(descriptor, start + written, (nuint)(data.Length - written));
                    if (count <= 0)
                    {
                        return;
                    }

                    written += (int)count;
                }
            }
        }
        finally
        {
            _ = LibC.Close(descriptor);
        }
    }

    /// <summary>Gets the payload for a MIME type and writes it on a worker so a slow reader cannot stall the window.</summary>
    /// <param name="mimeType">The MIME type requested.</param>
    /// <param name="descriptor">The pipe to write; ownership passes to the worker.</param>
    private void ServeTransfer(string mimeType, int descriptor)
    {
        if (!_payloads.TryGetValue(mimeType, out var data))
        {
            _ = LibC.Close(descriptor);
            return;
        }

        _ = Task.Run(() => WriteAll(descriptor, data));
    }

    /// <summary>Forgets a published source once another client has taken the clipboard.</summary>
    /// <param name="source">The cancelled source.</param>
    private void Retire(WlDataSource source)
    {
        source.Destroy();
        if (!ReferenceEquals(_source, source))
        {
            return;
        }

        _source = null;
        _published = null;
        _payloads = [];
    }

    /// <summary>Destroys the source that owned the clipboard before the latest change.</summary>
    private void RetirePrevious()
    {
        _source?.Destroy();
        _source = null;
    }

    /// <summary>Reads an offer, preferring this application's lossless packet.</summary>
    /// <param name="offer">The offer.</param>
    /// <returns>The records, or null when nothing readable was offered.</returns>
    private List<(string Name, byte[] Data)>? ReadOffer(WlDataOffer offer)
    {
        if (offer.MimeTypes.Contains(ClipboardMimeMap.PrivatePacketMime))
        {
            var packet = Receive(offer, ClipboardMimeMap.PrivatePacketMime);
            return packet is null ? null : ClipboardPacket.Decode(packet);
        }

        return ReadExternal(offer);
    }

    /// <summary>Reads each recognised representation of a foreign offer.</summary>
    /// <param name="offer">The offer.</param>
    /// <returns>The records, or null when nothing readable was offered.</returns>
    private List<(string Name, byte[] Data)>? ReadExternal(WlDataOffer offer)
    {
        List<(string Name, byte[] Data)> records = [];
        HashSet<string> seen = [];
        var total = 0L;
        foreach (var mime in ClipboardMimeMap.Ordered(offer.MimeTypes))
        {
            var name = ClipboardMimeMap.CanonicalName(mime);
            if (name is null || !seen.Add(name))
            {
                continue;
            }

            var data = Receive(offer, mime);
            total += data?.Length ?? 0;
            if (data is null || total > ClipboardPacket.MaximumBytes)
            {
                return null;
            }

            records.Add((name, ClipboardMimeMap.InternalPayload(mime, data)));
        }

        return records.Count == 0 ? null : records;
    }

    /// <summary>Asks the offering client to write one representation and reads it.</summary>
    /// <param name="offer">The offer.</param>
    /// <param name="mime">The MIME type.</param>
    /// <returns>The bytes, or null on failure.</returns>
    private byte[]? Receive(WlDataOffer offer, string mime)
    {
        var ends = stackalloc int[PipeEnds];
        if (LibC.CreatePipe(ends, LibC.CloseOnExec) != 0)
        {
            return null;
        }

        var readEnd = ends[0];
        var writeEnd = ends[1];
        try
        {
            offer.Receive(mime, writeEnd);
        }
        finally
        {
            _ = LibC.Close(writeEnd);
        }

        _client.Connection.Flush();
        var bytes = ReadAll(readEnd);
        _ = LibC.Close(readEnd);
        return bytes;
    }
}
