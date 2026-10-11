// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Data another client offers for pasting or dropping (wl_data_offer).</summary>
internal sealed class WlDataOffer : WaylandObject
{
    /// <summary>The accept request opcode.</summary>
    private const int AcceptRequest = 0;

    /// <summary>The receive request opcode.</summary>
    private const int ReceiveRequest = 1;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 2;

    /// <summary>The finish request opcode.</summary>
    private const int FinishRequest = 3;

    /// <summary>The set_actions request opcode.</summary>
    private const int SetActionsRequest = 4;

    /// <summary>The offer event opcode.</summary>
    private const int OfferEvent = 0;

    /// <summary>The source_actions event opcode.</summary>
    private const int SourceActionsEvent = 1;

    /// <summary>The action event opcode.</summary>
    private const int ActionEvent = 2;

    /// <summary>Whether the destroy request was sent.</summary>
    private bool _destroyed;

    /// <summary>Initializes a new instance of the <see cref="WlDataOffer"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    /// <param name="id">The server-allocated object id.</param>
    internal WlDataOffer(WaylandConnection connection, uint id)
        : base(connection, id)
    {
    }

    /// <summary>Gets the MIME types the source offers, in the order announced.</summary>
    internal List<string> MimeTypes { get; } = [];

    /// <summary>Gets the drag-and-drop actions the source allows, as a mask of <see cref="DragActions"/>.</summary>
    internal uint SourceActions { get; private set; }

    /// <summary>Gets the action the compositor selected for the drag, as <see cref="DragActions"/>.</summary>
    internal uint SelectedAction { get; private set; }

    /// <summary>Gets or sets the method that is called when the selected action changes.</summary>
    internal Action<uint>? ActionChanged { get; set; }

    /// <summary>Tells the source whether this offer accepts a MIME type at the drop position.</summary>
    /// <param name="serial">The serial of the enter event of the drag.</param>
    /// <param name="mimeType">The accepted MIME type, or null to refuse the drop.</param>
    internal void Accept(uint serial, string? mimeType)
    {
        var writer = Request(AcceptRequest);
        writer.WriteUInt(serial);
        if (mimeType is null)
        {
            writer.WriteNullString();
        }
        else
        {
            writer.WriteString(mimeType);
        }

        writer.End();
    }

    /// <summary>Requests the data in one MIME type through a pipe.</summary>
    /// <param name="mimeType">The MIME type.</param>
    /// <param name="writeDescriptor">The write end of the pipe, which the source writes the data to.</param>
    internal void Receive(string mimeType, int writeDescriptor)
    {
        var writer = Request(ReceiveRequest);
        writer.WriteString(mimeType);
        writer.End();
        Connection.FlushWithDescriptor(writeDescriptor);
    }

    /// <summary>Tells the compositor which actions the destination supports and which it prefers.</summary>
    /// <param name="actions">The supported actions, as a mask of <see cref="DragActions"/>.</param>
    /// <param name="preferred">The preferred action, as <see cref="DragActions"/>.</param>
    internal void SetActions(uint actions, uint preferred)
    {
        var writer = Request(SetActionsRequest);
        writer.WriteUInt(actions);
        writer.WriteUInt(preferred);
        writer.End();
    }

    /// <summary>Tells the source the drop was performed and the data was read.</summary>
    internal void Finish()
    {
        var writer = Request(FinishRequest);
        writer.End();
    }

    /// <summary>Destroys the offer once.</summary>
    internal void Destroy()
    {
        if (_destroyed)
        {
            return;
        }

        _destroyed = true;
        ActionChanged = null;
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc/>
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            OfferEvent => AnnounceMime(ref body),
            SourceActionsEvent => AnnounceSourceActions(ref body),
            ActionEvent => AnnounceAction(ref body),
            _ => false,
        };
    }

    /// <summary>Records a MIME type the source offers.</summary>
    /// <param name="body">The event body.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceMime(ref WireReader body)
    {
        MimeTypes.Add(Encoding.UTF8.GetString(body.ReadString()));
        return true;
    }

    /// <summary>Records the actions the source allows.</summary>
    /// <param name="body">The event body.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceSourceActions(ref WireReader body)
    {
        SourceActions = body.ReadUInt();
        return true;
    }

    /// <summary>Records the action the compositor selected.</summary>
    /// <param name="body">The event body.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceAction(ref WireReader body)
    {
        SelectedAction = body.ReadUInt();
        ActionChanged?.Invoke(SelectedAction);
        return true;
    }
}
