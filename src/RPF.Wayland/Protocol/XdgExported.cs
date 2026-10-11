// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>An exported surface reference, valid until disposed.</summary>
internal sealed class XdgExported : WaylandObject, IDisposable
{
    /// <summary>Whether the exported reference has been destroyed.</summary>
    private bool _destroyed;

    /// <summary>Initializes a new instance of the <see cref="XdgExported"/> class.</summary>
    /// <param name="connection">The connection.</param>
    internal XdgExported(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the callback receiving the compositor's handle.</summary>
    internal Action<string>? HandleReceived { get; set; }

    /// <summary>Gets or sets the callback invoked on destruction.</summary>
    internal Action<XdgExported>? Retired { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_destroyed)
        {
            return;
        }

        _destroyed = true;
        HandleReceived = null;
        var writer = Request(0);
        writer.End();
        Retired?.Invoke(this);
        Retired = null;
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode != 0 || _destroyed)
        {
            return;
        }

        HandleReceived?.Invoke(Encoding.UTF8.GetString(body.ReadString()));
    }
}
