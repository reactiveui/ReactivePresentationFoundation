// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;
using RPF.Wayland.Interop;
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Takes part in the drag and drop of the compositor: it receives drags over the surfaces of this client and starts drags from them.</summary>
internal sealed unsafe class WaylandDragDrop
{
    /// <summary>The number of ends of a pipe.</summary>
    private const int PipeEnds = 2;

    /// <summary>The client that owns the connection.</summary>
    private readonly WaylandClient _client;

    /// <summary>The data device manager that creates the sources.</summary>
    private readonly WlDataDeviceManager _manager;

    /// <summary>The data device of the seat.</summary>
    private readonly WlDataDevice _device;

    /// <summary>The source of the drag that this client started, or null.</summary>
    private WlDataSource? _source;

    /// <summary>The data of the source by MIME type.</summary>
    private Dictionary<string, byte[]> _payloads = [];

    /// <summary>The offer of the drag that is over a surface of this client, or null.</summary>
    private WlDataOffer? _offer;

    /// <summary>The serial of the last enter event of a drag.</summary>
    private uint _enterSerial;

    /// <summary>Whether this channel was retired.</summary>
    private bool _retired;

    /// <summary>Initializes a new instance of the <see cref="WaylandDragDrop"/> class.</summary>
    /// <param name="client">The client that owns the connection.</param>
    /// <param name="manager">The data device manager.</param>
    /// <param name="device">The data device of the seat.</param>
    private WaylandDragDrop(WaylandClient client, WlDataDeviceManager manager, WlDataDevice device)
    {
        _client = client;
        _manager = manager;
        _device = device;
        device.DragEntered = OnEntered;
        device.DragMoved = OnMoved;
        device.DragLeft = OnLeft;
        device.Dropped = OnDropped;
    }

    /// <summary>Gets or sets the method that is called when a drag enters a surface, with the surface id, the position, the formats of the data and the actions of the source.</summary>
    internal Action<uint, double, double, IReadOnlyList<string>, uint>? Entered { get; set; }

    /// <summary>Gets or sets the method that is called when the drag moves over the surface it entered.</summary>
    internal Action<double, double>? Moved { get; set; }

    /// <summary>Gets or sets the method that is called when the drag left the surface without a drop.</summary>
    internal Action? Left { get; set; }

    /// <summary>Gets or sets the method that is called when the drag was dropped on the surface.</summary>
    internal Action? Dropped { get; set; }

    /// <summary>Gets or sets the method that is called with the MIME type the destination accepts when a drag started here, or null when it accepts none.</summary>
    internal Action<string?>? SourceTargeted { get; set; }

    /// <summary>Gets or sets the method that is called with the action the compositor selected for a drag started here, as <see cref="DragActions"/>.</summary>
    internal Action<uint>? SourceActionSelected { get; set; }

    /// <summary>Gets or sets the method that is called when a drag started here is released over a destination.</summary>
    internal Action? SourceDropPerformed { get; set; }

    /// <summary>Gets or sets the method that is called when the destination of a drag started here read all the data.</summary>
    internal Action? SourceFinished { get; set; }

    /// <summary>Gets or sets the method that is called when a drag started here was cancelled.</summary>
    internal Action? SourceCancelled { get; set; }

    /// <summary>Creates the channel for the seat of a client.</summary>
    /// <param name="client">The client.</param>
    /// <returns>The channel, or null when the compositor offers no seat or data device manager.</returns>
    internal static WaylandDragDrop? TryCreate(WaylandClient client)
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

    /// <summary>Retires the channel and the drag that runs on it.</summary>
    internal void Retire()
    {
        if (_retired)
        {
            return;
        }

        _retired = true;
        RetireSource();
        _device.EndDrag();
        _offer = null;
        _device.Release(_client.BoundVersion(WaylandClient.DataDeviceManagerInterface));
        Entered = null;
        Moved = null;
        Left = null;
        Dropped = null;
        ClearSourceCallbacks();
    }

    /// <summary>Tells the source of the drag which format and action this client takes at the current position.</summary>
    /// <param name="format">The name of the data format that is accepted, or null to refuse the drop at this position.</param>
    /// <param name="actions">The actions this client supports, as a mask of <see cref="DragActions"/>.</param>
    /// <param name="preferred">The preferred action, as <see cref="DragActions"/>.</param>
    internal void Accept(string? format, uint actions, uint preferred)
    {
        if (_offer is not { } offer || _retired)
        {
            return;
        }

        offer.Accept(_enterSerial, format is null ? null : DragMimeMap.MimeFor(format, offer.MimeTypes));
        offer.SetActions(actions, preferred);
        _client.Connection.Flush();
    }

    /// <summary>Gets the actions the source of the drag over this client allows.</summary>
    /// <returns>The actions, as a mask of <see cref="DragActions"/>.</returns>
    internal uint GetSourceActions() => _offer?.SourceActions ?? DragActions.None;

    /// <summary>Gets the action the compositor selected for the drag over this client.</summary>
    /// <returns>The action, as <see cref="DragActions"/>.</returns>
    internal uint GetSelectedAction() => _offer?.SelectedAction ?? DragActions.None;

    /// <summary>Reads the data of the drag in a format through the pipe of the offer.</summary>
    /// <param name="format">The name of the data format.</param>
    /// <returns>The data, or null when the format is not offered or the source did not deliver it in time.</returns>
    internal byte[]? Read(string format)
    {
        return _offer is { } offer && !_retired && DragMimeMap.MimeFor(format, offer.MimeTypes) is { } mime ? Receive(offer, mime) : null;
    }

    /// <summary>Ends the drag over this client after a drop, which tells the source whether the data was taken.</summary>
    /// <param name="taken">Whether the data was read and used.</param>
    internal void End(bool taken)
    {
        if (_offer is { } offer && !_retired && taken)
        {
            offer.Finish();
        }

        _offer = null;
        _device.EndDrag();
        _client.Connection.Flush();
    }

    /// <summary>Starts a drag from a surface of this client.</summary>
    /// <param name="records">The data of the drag, as names of data formats and bytes.</param>
    /// <param name="actions">The actions the source allows, as a mask of <see cref="DragActions"/>.</param>
    /// <param name="originSurface">The id of the surface the drag starts from.</param>
    /// <returns><see langword="true"/> when the compositor was asked to start the drag.</returns>
    internal bool BeginDrag(List<(string Name, byte[] Data)> records, uint actions, uint originSurface)
    {
        ArgumentNullException.ThrowIfNull(records);
        _ = _client.Pump();
        var serial = _client.Connection.InputSerial;
        if (_retired || _source is not null || serial == 0 || records.Count > ClipboardPacket.MaximumFormats)
        {
            return false;
        }

        var payloads = BuildPayloads(records);
        var source = _manager.CreateDataSource();
        foreach (var mime in payloads.Keys)
        {
            source.Offer(mime);
        }

        source.SetActions(actions);
        source.SendRequested = ServeTransfer;
        source.Targeted = mime => SourceTargeted?.Invoke(mime);
        source.ActionSelected = action => SourceActionSelected?.Invoke(action);
        source.DropPerformed = () => SourceDropPerformed?.Invoke();
        source.Finished = () => Complete(source, SourceFinished);
        source.Cancelled = () => Complete(source, SourceCancelled);
        _source = source;
        _payloads = payloads;
        _device.StartDrag(source, originSurface, 0, serial);
        _client.Connection.Flush();
        return true;
    }

    /// <summary>Cancels the drag that was started here.</summary>
    internal void CancelDrag()
    {
        RetireSource();
        _client.Connection.Flush();
    }

    /// <summary>Gets the data of a drag by MIME type.</summary>
    /// <param name="records">The data as names of data formats and bytes.</param>
    /// <returns>The data by MIME type, including the packet that other applications of this framework read.</returns>
    private static Dictionary<string, byte[]> BuildPayloads(List<(string Name, byte[] Data)> records)
    {
        Dictionary<string, byte[]> payloads = new() { [ClipboardMimeMap.PrivatePacketMime] = ClipboardPacket.Encode(records) };
        foreach (var (name, data) in records)
        {
            foreach (var mime in DragMimeMap.ExternalMimes(name, data))
            {
                _ = payloads.TryAdd(mime, data);
            }
        }

        return payloads;
    }

    /// <summary>Writes data to a pipe and closes it.</summary>
    /// <param name="descriptor">The write end of the pipe.</param>
    /// <param name="data">The data.</param>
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

    /// <summary>Reports a drag that entered a surface.</summary>
    /// <param name="serial">The serial of the enter event.</param>
    /// <param name="surface">The id of the surface.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="offer">The offer of the drag, or null when it has no data for this client.</param>
    private void OnEntered(uint serial, uint surface, double x, double y, WlDataOffer? offer)
    {
        _enterSerial = serial;
        _offer = offer;
        if (offer is null)
        {
            return;
        }

        Entered?.Invoke(surface, x, y, DragMimeMap.Formats(offer.MimeTypes), offer.SourceActions);
    }

    /// <summary>Reports the position of the drag over the surface.</summary>
    /// <param name="time">The time of the event.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    private void OnMoved(uint time, double x, double y)
    {
        _ = time;
        if (_offer is null)
        {
            return;
        }

        Moved?.Invoke(x, y);
    }

    /// <summary>Reports that the drag left the surface, unless it was dropped on it.</summary>
    private void OnLeft()
    {
        if (_offer is null)
        {
            return;
        }

        _offer = null;
        _device.EndDrag();
        Left?.Invoke();
    }

    /// <summary>Reports that the drag was dropped on the surface.</summary>
    private void OnDropped()
    {
        if (_offer is null)
        {
            return;
        }

        Dropped?.Invoke();
    }

    /// <summary>Answers a request of a destination for the data of the drag.</summary>
    /// <param name="mimeType">The MIME type that is requested.</param>
    /// <param name="descriptor">The write end of the pipe.</param>
    private void ServeTransfer(string mimeType, int descriptor)
    {
        if (!_payloads.TryGetValue(mimeType, out var data))
        {
            _ = LibC.Close(descriptor);
            return;
        }

        _ = Task.Run(() => WriteAll(descriptor, data));
    }

    /// <summary>Ends a drag that was started here and tells the application.</summary>
    /// <param name="source">The source of the drag.</param>
    /// <param name="notification">The notification of the application.</param>
    private void Complete(WlDataSource source, Action? notification)
    {
        if (!ReferenceEquals(_source, source))
        {
            return;
        }

        RetireSource();
        notification?.Invoke();
    }

    /// <summary>Destroys the source of the drag that was started here.</summary>
    private void RetireSource()
    {
        _source?.Destroy();
        _source = null;
        _payloads = [];
    }

    /// <summary>Forgets the callbacks of the drag that was started here.</summary>
    private void ClearSourceCallbacks()
    {
        SourceTargeted = null;
        SourceActionSelected = null;
        SourceDropPerformed = null;
        SourceFinished = null;
        SourceCancelled = null;
    }

    /// <summary>Reads the data of an offer in one MIME type through a pipe.</summary>
    /// <param name="offer">The offer.</param>
    /// <param name="mime">The MIME type.</param>
    /// <returns>The data, or null when it could not be read.</returns>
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
        var bytes = WaylandClipboard.ReadAll(readEnd);
        _ = LibC.Close(readEnd);
        return bytes;
    }
}
