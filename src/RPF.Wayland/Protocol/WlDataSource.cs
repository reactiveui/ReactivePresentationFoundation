// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Interop;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Data this client offers to others (wl_data_source).</summary>
internal sealed class WlDataSource : WaylandObject
{
    /// <summary>The offer request opcode.</summary>
    private const int OfferRequest = 0;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 1;

    /// <summary>The send event opcode.</summary>
    private const int SendEvent = 1;

    /// <summary>The cancelled event opcode.</summary>
    private const int CancelledEvent = 2;

    /// <summary>Whether replacement or cancellation has already retired this source.</summary>
    private bool _destroyed;

    /// <summary>Initializes a new instance of the <see cref="WlDataSource"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlDataSource(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when a client wants a representation, with the MIME type and the pipe to write; the handler owns the descriptor.</summary>
    internal Action<string, int>? SendRequested { get; set; }

    /// <summary>Gets or sets the handler called when another client replaced this selection.</summary>
    internal Action? Cancelled { get; set; }

    /// <summary>Advertises a MIME type this source can provide.</summary>
    /// <param name="mimeType">The MIME type.</param>
    internal void Offer(string mimeType)
    {
        var writer = Request(OfferRequest);
        writer.WriteString(mimeType);
        writer.End();
    }

    /// <summary>Destroys the source.</summary>
    internal void Destroy()
    {
        if (_destroyed)
        {
            return;
        }

        _destroyed = true;
        SendRequested = null;
        Cancelled = null;
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            SendEvent => AnnounceSend(ref body),
            CancelledEvent => AnnounceCancelled(),
            _ => false,
        };
    }

    /// <summary>Reads a send event and passes the pipe to the handler.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceSend(ref WireReader body)
    {
        var mimeType = Encoding.UTF8.GetString(body.ReadString());
        var descriptor = Connection.TakeDescriptor();
        if (_destroyed || SendRequested is not { } handler)
        {
            _ = LibC.Close(descriptor);
        }
        else
        {
            handler(mimeType, descriptor);
        }

        return true;
    }

    /// <summary>Notifies the handler that the selection was replaced.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceCancelled()
    {
        if (_destroyed)
        {
            return true;
        }

        Cancelled?.Invoke();
        return true;
    }
}
