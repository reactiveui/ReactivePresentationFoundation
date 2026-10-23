// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A transient window such as a menu, positioned by the compositor (xdg_popup).</summary>
internal sealed class XdgPopup : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The reposition request opcode, since version 3.</summary>
    private const int RepositionRequest = 2;

    /// <summary>The configure event opcode.</summary>
    private const int ConfigureEvent = 0;

    /// <summary>The popup_done event opcode.</summary>
    private const int PopupDoneEvent = 1;

    /// <summary>Initializes a new instance of the <see cref="XdgPopup"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal XdgPopup(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when the compositor places the popup, with its x, y, width and height relative to the parent.</summary>
    internal Action<int, int, int, int>? Configured { get; set; }

    /// <summary>Gets or sets the handler called when the compositor dismisses the popup.</summary>
    internal Action? Dismissed { get; set; }

    /// <summary>Moves the popup using a new positioner.</summary>
    /// <param name="positioner">The new placement.</param>
    /// <param name="token">A token echoed in the repositioned event.</param>
    internal void Reposition(XdgPositioner positioner, uint token)
    {
        ArgumentNullException.ThrowIfNull(positioner);
        var writer = Request(RepositionRequest);
        writer.WriteUInt(positioner.Id);
        writer.WriteUInt(token);
        writer.End();
    }

    /// <summary>Destroys the popup.</summary>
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
            ConfigureEvent => AnnounceConfigure(ref body),
            PopupDoneEvent => AnnounceDismissed(),
            _ => false,
        };
    }

    /// <summary>Reads a configure event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceConfigure(ref WireReader body)
    {
        var x = body.ReadInt();
        var y = body.ReadInt();
        var width = body.ReadInt();
        Configured?.Invoke(x, y, width, body.ReadInt());
        return true;
    }

    /// <summary>Notifies the handler that the popup was dismissed.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceDismissed()
    {
        Dismissed?.Invoke();
        return true;
    }
}
