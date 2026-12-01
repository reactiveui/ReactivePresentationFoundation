// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Imports a single-plane DMA-BUF without transferring pixel bytes over the socket.</summary>
/// <param name="connection">The owning connection.</param>
internal sealed class ZwpLinuxDmabuf(WaylandConnection connection) : WaylandObject(connection, connection.AllocateId())
{
    /// <summary>The advertised global name.</summary>
    internal const string InterfaceName = "zwp_linux_dmabuf_v1";

    /// <summary>The version that advertises formats and modifiers without a feedback object.</summary>
    internal const uint Version = 3;

    /// <summary>The compositor's advertised format and layout pairs.</summary>
    private readonly HashSet<(uint Format, ulong Modifier)> _formats = [];

    /// <summary>Asks the compositor to import an advertised buffer layout.</summary>
    /// <param name="plane">The descriptor and layout of the exported plane.</param>
    /// <param name="width">The buffer width.</param>
    /// <param name="height">The buffer height.</param>
    /// <returns>The imported buffer, or null if unsupported or refused.</returns>
    internal WlBuffer? TryImport(DmaBufferPlane plane, int width, int height)
    {
        const int CreateParams = 1;
        if (!_formats.Contains((plane.Format, plane.Modifier)))
        {
            return null;
        }

        var parameters = Connection.Add(new ZwpLinuxBufferParams(Connection));
        var writer = Request(CreateParams);
        writer.WriteUInt(parameters.Id);
        writer.End();
        try
        {
            parameters.Create(plane, width, height);
            Connection.Roundtrip();
            return parameters.Buffer;
        }
        finally
        {
            parameters.Destroy();
        }
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        const int ModifierEvent = 1;
        if (opcode == ModifierEvent)
        {
            var format = body.ReadUInt();
            var high = body.ReadUInt();
            var low = body.ReadUInt();
            _ = _formats.Add((format, ((ulong)high << 32) | low));
        }
    }
}
