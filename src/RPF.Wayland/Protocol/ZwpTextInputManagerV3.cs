// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates the per-seat text input objects of the text-input-unstable-v3 protocol.</summary>
internal sealed class ZwpTextInputManagerV3 : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "zwp_text_input_manager_v3";

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The get_text_input request opcode.</summary>
    private const int GetTextInputRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="ZwpTextInputManagerV3"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal ZwpTextInputManagerV3(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates the text input object of a seat.</summary>
    /// <param name="seat">The seat.</param>
    /// <returns>The text input.</returns>
    internal ZwpTextInputV3 GetTextInput(WlSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        var input = Connection.Add<ZwpTextInputV3>(new(Connection));
        var writer = Request(GetTextInputRequest);
        writer.WriteUInt(input.Id);
        writer.WriteUInt(seat.Id);
        writer.End();
        return input;
    }

    /// <summary>Destroys the manager. Text inputs that it created stay valid.</summary>
    internal void Destroy()
    {
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
    }
}
