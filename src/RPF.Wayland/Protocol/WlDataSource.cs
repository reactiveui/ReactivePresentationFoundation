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

    /// <summary>The set_actions request opcode.</summary>
    private const int SetActionsRequest = 2;

    /// <summary>The target event opcode.</summary>
    private const int TargetEvent = 0;

    /// <summary>The send event opcode.</summary>
    private const int SendEvent = 1;

    /// <summary>The cancelled event opcode.</summary>
    private const int CancelledEvent = 2;

    /// <summary>The dnd_drop_performed event opcode.</summary>
    private const int DropPerformedEvent = 3;

    /// <summary>The dnd_finished event opcode.</summary>
    private const int FinishedEvent = 4;

    /// <summary>The action event opcode.</summary>
    private const int ActionEvent = 5;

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

    /// <summary>Gets or sets the method that is called with the MIME type the destination accepts, or null when it accepts none.</summary>
    internal Action<string?>? Targeted { get; set; }

    /// <summary>Gets or sets the method that is called when the user released the pointer over a destination.</summary>
    internal Action? DropPerformed { get; set; }

    /// <summary>Gets or sets the method that is called when the destination read all the data and finished.</summary>
    internal Action? Finished { get; set; }

    /// <summary>Gets or sets the method that is called with the action the compositor selected, as <see cref="DragActions"/>.</summary>
    internal Action<uint>? ActionSelected { get; set; }

    /// <summary>Advertises a MIME type this source can provide.</summary>
    /// <param name="mimeType">The MIME type.</param>
    internal void Offer(string mimeType)
    {
        var writer = Request(OfferRequest);
        writer.WriteString(mimeType);
        writer.End();
    }

    /// <summary>Tells the compositor which actions a drag with this source allows.</summary>
    /// <param name="actions">The allowed actions, as a mask of <see cref="DragActions"/>.</param>
    internal void SetActions(uint actions)
    {
        var writer = Request(SetActionsRequest);
        writer.WriteUInt(actions);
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
        Targeted = null;
        DropPerformed = null;
        Finished = null;
        ActionSelected = null;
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
            TargetEvent => AnnounceTarget(ref body),
            DropPerformedEvent => Announce(DropPerformed),
            FinishedEvent => Announce(Finished),
            ActionEvent => AnnounceAction(ref body),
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

    /// <summary>Reports the MIME type the destination accepts.</summary>
    /// <param name="body">The event body.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceTarget(ref WireReader body)
    {
        var mime = body.ReadString();
        if (_destroyed)
        {
            return true;
        }

        Targeted?.Invoke(mime.IsEmpty ? null : Encoding.UTF8.GetString(mime));
        return true;
    }

    /// <summary>Reports the action the compositor selected.</summary>
    /// <param name="body">The event body.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceAction(ref WireReader body)
    {
        var action = body.ReadUInt();
        if (_destroyed)
        {
            return true;
        }

        ActionSelected?.Invoke(action);
        return true;
    }

    /// <summary>Calls a notification that carries no data.</summary>
    /// <param name="notification">The notification, which is not called once the source is destroyed.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool Announce(Action? notification)
    {
        if (_destroyed)
        {
            return true;
        }

        notification?.Invoke();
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
