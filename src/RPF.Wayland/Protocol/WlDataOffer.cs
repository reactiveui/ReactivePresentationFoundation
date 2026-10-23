// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Data another client offers for pasting or dropping (wl_data_offer).</summary>
internal sealed class WlDataOffer : WaylandObject
{
    /// <summary>The receive request opcode.</summary>
    private const int ReceiveRequest = 1;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 2;

    /// <summary>The offer event opcode.</summary>
    private const int OfferEvent = 0;

    /// <summary>Initializes a new instance of the <see cref="WlDataOffer"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    /// <param name="id">The server-allocated object id.</param>
    internal WlDataOffer(WaylandConnection connection, uint id)
        : base(connection, id)
    {
    }

    /// <summary>Gets the MIME types the source offers, in the order announced.</summary>
    internal List<string> MimeTypes { get; } = [];

    /// <summary>Asks the source to write a representation into a pipe.</summary>
    /// <param name="mimeType">The MIME type to receive.</param>
    /// <param name="writeDescriptor">The write end of the pipe; the caller closes its own copy afterwards.</param>
    internal void Receive(string mimeType, int writeDescriptor)
    {
        var writer = Request(ReceiveRequest);
        writer.WriteString(mimeType);
        writer.End();
        Connection.FlushWithDescriptor(writeDescriptor);
    }

    /// <summary>Destroys the offer.</summary>
    internal void Destroy()
    {
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode != OfferEvent)
        {
            return;
        }

        MimeTypes.Add(Encoding.UTF8.GetString(body.ReadString()));
    }
}
