// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>The blur of one surface (org_kde_kwin_blur): the compositor blurs what is behind the surface where the surface is not opaque.</summary>
internal sealed class KwinBlur : WaylandObject
{
    /// <summary>The commit request opcode.</summary>
    private const int CommitRequest = 0;

    /// <summary>The release request opcode.</summary>
    private const int ReleaseRequest = 2;

    /// <summary>Initializes a new instance of the <see cref="KwinBlur"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal KwinBlur(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Makes the pending blur state current when the surface is committed next.</summary>
    internal void Commit() => Request(CommitRequest).End();

    /// <summary>Releases the blur object. The blur stays in effect until the manager unsets it.</summary>
    internal void Release() => Request(ReleaseRequest).End();

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
    }
}
