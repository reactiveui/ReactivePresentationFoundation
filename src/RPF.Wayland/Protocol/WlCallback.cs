// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Reports completion of a sync or frame request (wl_callback).</summary>
internal sealed class WlCallback : WaylandObject
{
    /// <summary>The done event opcode, a destructor event.</summary>
    private const int DoneEvent = 0;

    /// <summary>Initializes a new instance of the <see cref="WlCallback"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlCallback(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called once when the request this callback was created for has completed.</summary>
    internal Action? Done { get; set; }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode != DoneEvent)
        {
            return;
        }

        _ = body.ReadUInt();
        Done?.Invoke();
    }
}
