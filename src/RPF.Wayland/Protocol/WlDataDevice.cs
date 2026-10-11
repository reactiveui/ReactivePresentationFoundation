// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>The clipboard and drag-and-drop channel of one seat (wl_data_device).</summary>
internal sealed class WlDataDevice : WaylandObject
{
    /// <summary>The start_drag request opcode.</summary>
    private const int StartDragRequest = 0;

    /// <summary>The set_selection request opcode.</summary>
    private const int SetSelectionRequest = 1;

    /// <summary>The release request opcode.</summary>
    private const int ReleaseRequest = 2;

    /// <summary>The first version supporting release.</summary>
    private const uint ReleaseVersion = 2;

    /// <summary>The data_offer event opcode.</summary>
    private const int DataOfferEvent = 0;

    /// <summary>The enter event opcode.</summary>
    private const int EnterEvent = 1;

    /// <summary>The leave event opcode.</summary>
    private const int LeaveEvent = 2;

    /// <summary>The motion event opcode.</summary>
    private const int MotionEvent = 3;

    /// <summary>The drop event opcode.</summary>
    private const int DropEvent = 4;

    /// <summary>The selection event opcode.</summary>
    private const int SelectionEvent = 5;

    /// <summary>The offers announced and not yet destroyed, by id.</summary>
    private readonly Dictionary<uint, WlDataOffer> _offers = [];

    /// <summary>Whether this device has been retired.</summary>
    private bool _released;

    /// <summary>Initializes a new instance of the <see cref="WlDataDevice"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlDataDevice(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets the offer currently holding the clipboard, or null when it is empty or ours.</summary>
    internal WlDataOffer? Selection { get; private set; }

    /// <summary>Gets the offer of the drag that is over a surface of this client, or null.</summary>
    internal WlDataOffer? DragOffer { get; private set; }

    /// <summary>Gets or sets the method that is called when a drag enters a surface, with the serial, the surface id, the position and its offer.</summary>
    internal Action<uint, uint, double, double, WlDataOffer?>? DragEntered { get; set; }

    /// <summary>Gets or sets the method that is called when the drag leaves the surface it entered.</summary>
    internal Action? DragLeft { get; set; }

    /// <summary>Gets or sets the method that is called with the time and the position when the drag moves over the surface.</summary>
    internal Action<uint, double, double>? DragMoved { get; set; }

    /// <summary>Gets or sets the method that is called when the drag is dropped on the surface.</summary>
    internal Action? Dropped { get; set; }

    /// <summary>Starts a drag with a data source.</summary>
    /// <param name="source">The source of the data, or null for a drag that only another surface of this client can take.</param>
    /// <param name="origin">The id of the surface the drag starts from.</param>
    /// <param name="icon">The id of the surface that is shown at the pointer during the drag, or 0.</param>
    /// <param name="serial">The serial of the button press that started the drag.</param>
    internal void StartDrag(WlDataSource? source, uint origin, uint icon, uint serial)
    {
        var writer = Request(StartDragRequest);
        writer.WriteUInt(source?.Id ?? 0);
        writer.WriteUInt(origin);
        writer.WriteUInt(icon);
        writer.WriteUInt(serial);
        writer.End();
    }

    /// <summary>Destroys the offer of the drag once the drag ended on this client.</summary>
    internal void EndDrag()
    {
        var offer = DragOffer;
        DragOffer = null;
        if (offer is null)
        {
            return;
        }

        _ = _offers.Remove(offer.Id);
        offer.Destroy();
    }

    /// <summary>Retires this device and its outstanding offers.</summary>
    /// <param name="version">The bound data-device manager version.</param>
    internal void Release(uint version)
    {
        if (_released)
        {
            return;
        }

        _released = true;
        foreach (var offer in _offers.Values)
        {
            offer.Destroy();
        }

        _offers.Clear();
        Selection = null;
        DragOffer = null;
        DragEntered = null;
        DragLeft = null;
        DragMoved = null;
        Dropped = null;
        if (version < ReleaseVersion)
        {
            return;
        }

        var writer = Request(ReleaseRequest);
        writer.End();
    }

    /// <summary>Takes ownership of the clipboard, or clears it when the source is null.</summary>
    /// <param name="source">The source, or null to clear.</param>
    /// <param name="serial">The serial of the input event that caused the request.</param>
    internal void SetSelection(WlDataSource? source, uint serial)
    {
        var writer = Request(SetSelectionRequest);
        writer.WriteUInt(source?.Id ?? 0);
        writer.WriteUInt(serial);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            DataOfferEvent => AnnounceOffer(ref body),
            EnterEvent => AnnounceEnter(ref body),
            LeaveEvent => AnnounceLeave(),
            MotionEvent => AnnounceMotion(ref body),
            DropEvent => AnnounceDrop(),
            SelectionEvent => AnnounceSelection(ref body),
            _ => false,
        };
    }

    /// <summary>Registers a newly announced offer so its MIME types are collected.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceOffer(ref WireReader body)
    {
        var offer = Connection.Add<WlDataOffer>(new(Connection, body.ReadUInt()));
        if (_released)
        {
            offer.Destroy();
            return true;
        }

        _offers[offer.Id] = offer;
        return true;
    }

    /// <summary>Reports a drag that entered a surface of this client.</summary>
    /// <param name="body">The event body.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceEnter(ref WireReader body)
    {
        var serial = body.ReadUInt();
        var surface = body.ReadUInt();
        var x = body.ReadFixed();
        var y = body.ReadFixed();
        var id = body.ReadUInt();
        if (_released)
        {
            return true;
        }

        DragOffer = _offers.GetValueOrDefault(id);
        DragEntered?.Invoke(serial, surface, x, y, DragOffer);
        return true;
    }

    /// <summary>Reports that the drag left the surface it entered.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceLeave()
    {
        if (_released)
        {
            return true;
        }

        DragLeft?.Invoke();
        return true;
    }

    /// <summary>Reports the position of the drag over the surface.</summary>
    /// <param name="body">The event body.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceMotion(ref WireReader body)
    {
        var time = body.ReadUInt();
        var x = body.ReadFixed();
        var y = body.ReadFixed();
        if (_released)
        {
            return true;
        }

        DragMoved?.Invoke(time, x, y);
        return true;
    }

    /// <summary>Reports that the drag was dropped on the surface.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceDrop()
    {
        if (_released)
        {
            return true;
        }

        Dropped?.Invoke();
        return true;
    }

    /// <summary>Switches to the offer the compositor named and frees the offers it replaced.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceSelection(ref WireReader body)
    {
        var id = body.ReadUInt();
        if (_released)
        {
            return true;
        }

        Selection = _offers.GetValueOrDefault(id);
        foreach (var (key, offer) in _offers)
        {
            if (key == id || ReferenceEquals(offer, DragOffer))
            {
                continue;
            }

            offer.Destroy();
        }

        _offers.Clear();
        if (DragOffer is not null)
        {
            _offers[DragOffer.Id] = DragOffer;
        }

        if (Selection is null)
        {
            return true;
        }

        _offers[id] = Selection;
        return true;
    }
}
