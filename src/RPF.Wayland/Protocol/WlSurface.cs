// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A rectangular area of pixels that the compositor shows (wl_surface).</summary>
internal sealed class WlSurface : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The attach request opcode.</summary>
    private const int AttachRequest = 1;

    /// <summary>The set_input_region request opcode.</summary>
    private const int SetInputRegionRequest = 5;

    /// <summary>The frame request opcode.</summary>
    private const int FrameRequest = 3;

    /// <summary>The commit request opcode.</summary>
    private const int CommitRequest = 6;

    /// <summary>The set_buffer_scale request opcode.</summary>
    private const int SetBufferScaleRequest = 8;

    /// <summary>The damage_buffer request opcode.</summary>
    private const int DamageBufferRequest = 9;

    /// <summary>The enter event opcode.</summary>
    private const int EnterEvent = 0;

    /// <summary>The leave event opcode.</summary>
    private const int LeaveEvent = 1;

    /// <summary>The preferred_buffer_scale event opcode.</summary>
    private const int PreferredBufferScaleEvent = 2;

    /// <summary>Initializes a new instance of the <see cref="WlSurface"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlSurface(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when the surface enters an output, with the output's id.</summary>
    internal Action<uint>? OutputEntered { get; set; }

    /// <summary>Gets or sets the handler called when the surface leaves an output, with the output's id.</summary>
    internal Action<uint>? OutputLeft { get; set; }

    /// <summary>Gets or sets the handler called when the compositor reports the preferred integer buffer scale.</summary>
    internal Action<int>? PreferredScaleChanged { get; set; }

    /// <summary>Attaches a buffer, or none to unmap the surface.</summary>
    /// <param name="buffer">The buffer, or null.</param>
    internal void Attach(WlBuffer? buffer)
    {
        var writer = Request(AttachRequest);
        writer.WriteUInt(buffer?.Id ?? 0);
        writer.WriteInt(0);
        writer.WriteInt(0);
        writer.End();
    }

    /// <summary>Marks a region of the buffer as changed.</summary>
    /// <param name="x">The left edge in buffer pixels.</param>
    /// <param name="y">The top edge in buffer pixels.</param>
    /// <param name="width">The width in buffer pixels.</param>
    /// <param name="height">The height in buffer pixels.</param>
    internal void DamageBuffer(int x, int y, int width, int height)
    {
        var writer = Request(DamageBufferRequest);
        writer.WriteInt(x);
        writer.WriteInt(y);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Requests a callback when the compositor wants the next frame.</summary>
    /// <returns>The callback.</returns>
    internal WlCallback Frame()
    {
        var callback = Connection.Add<WlCallback>(new(Connection));
        var writer = Request(FrameRequest);
        writer.WriteUInt(callback.Id);
        writer.End();
        return callback;
    }

    /// <summary>Sets the area that takes input, applied when the surface commits.</summary>
    /// <param name="region">The region, or null for the whole surface.</param>
    internal void SetInputRegion(WlRegion? region)
    {
        var writer = Request(SetInputRegionRequest);
        writer.WriteUInt(region?.Id ?? 0);
        writer.End();
    }

    /// <summary>Declares how many buffer pixels make one surface unit.</summary>
    /// <param name="scale">The integer scale.</param>
    internal void SetBufferScale(int scale)
    {
        var writer = Request(SetBufferScaleRequest);
        writer.WriteInt(scale);
        writer.End();
    }

    /// <summary>Applies the pending state.</summary>
    internal void Commit()
    {
        var writer = Request(CommitRequest);
        writer.End();
    }

    /// <summary>Destroys the surface.</summary>
    internal void Destroy()
    {
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            EnterEvent => AnnounceEnter(ref body),
            LeaveEvent => AnnounceLeave(ref body),
            PreferredBufferScaleEvent => AnnounceScale(ref body),
            _ => false,
        };
    }

    /// <summary>Reads an enter event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceEnter(ref WireReader body)
    {
        OutputEntered?.Invoke(body.ReadUInt());
        return true;
    }

    /// <summary>Reads a leave event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceLeave(ref WireReader body)
    {
        OutputLeft?.Invoke(body.ReadUInt());
        return true;
    }

    /// <summary>Reads a preferred_buffer_scale event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceScale(ref WireReader body)
    {
        PreferredScaleChanged?.Invoke(body.ReadInt());
        return true;
    }
}
