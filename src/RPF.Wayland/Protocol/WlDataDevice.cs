// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>The clipboard and drag-and-drop channel of one seat (wl_data_device).</summary>
internal sealed class WlDataDevice : WaylandObject
{
    /// <summary>The set_selection request opcode.</summary>
    private const int SetSelectionRequest = 1;

    /// <summary>The release request opcode.</summary>
    private const int ReleaseRequest = 2;

    /// <summary>The first version supporting release.</summary>
    private const uint ReleaseVersion = 2;

    /// <summary>The data_offer event opcode.</summary>
    private const int DataOfferEvent = 0;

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
            if (key == id)
            {
                continue;
            }

            offer.Destroy();
        }

        _offers.Clear();
        if (Selection is null)
        {
            return true;
        }

        _offers[id] = Selection;
        return true;
    }
}
