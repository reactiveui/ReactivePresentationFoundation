// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>The scale the compositor prefers for a surface, as a multiple of 1/120 (wp_fractional_scale_v1).</summary>
internal sealed class WpFractionalScaleV1 : WaylandObject
{
    /// <summary>The number of steps in a scale of one: the compositor sends the scale times 120.</summary>
    internal const int Denominator = 120;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The preferred_scale event opcode.</summary>
    private const int PreferredScaleEvent = 0;

    /// <summary>Initializes a new instance of the <see cref="WpFractionalScaleV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WpFractionalScaleV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the callback that runs when the compositor reports the preferred scale, with the scale as a number of 1/120.</summary>
    internal Action<uint>? PreferredScaleChanged { get; set; }

    /// <summary>Destroys the object.</summary>
    internal void Destroy()
    {
        PreferredScaleChanged = null;
        Request(DestroyRequest).End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode != PreferredScaleEvent)
        {
            return;
        }

        PreferredScaleChanged?.Invoke(body.ReadUInt());
    }
}
