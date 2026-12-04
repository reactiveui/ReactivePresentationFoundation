// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>The position and the size of an output in the logical compositor space (zxdg_output_v1).</summary>
internal sealed class ZxdgOutputV1 : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The logical_position event opcode.</summary>
    private const int LogicalPositionEvent = 0;

    /// <summary>The logical_size event opcode.</summary>
    private const int LogicalSizeEvent = 1;

    /// <summary>The done event opcode, which the compositor sends before version 3 to end a group of changes.</summary>
    private const int DoneEvent = 2;

    /// <summary>Initializes a new instance of the <see cref="ZxdgOutputV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal ZxdgOutputV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the callback that runs when the compositor reports the logical position, with the left and the top edge.</summary>
    internal Action<int, int>? PositionChanged { get; set; }

    /// <summary>Gets or sets the callback that runs when the compositor reports the logical size, with the width and the height.</summary>
    internal Action<int, int>? SizeChanged { get; set; }

    /// <summary>Gets or sets the callback that runs when a group of changes ends, which only versions before 3 send.</summary>
    internal Action? Done { get; set; }

    /// <summary>Destroys the object.</summary>
    internal void Destroy()
    {
        PositionChanged = null;
        SizeChanged = null;
        Done = null;
        Request(DestroyRequest).End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            LogicalPositionEvent => Report(PositionChanged, ref body),
            LogicalSizeEvent => Report(SizeChanged, ref body),
            DoneEvent => ReportDone(),
            _ => false,
        };
    }

    /// <summary>Reads two integers and passes them to a callback.</summary>
    /// <param name="callback">The callback, if there is one.</param>
    /// <param name="body">The event body.</param>
    /// <returns>Always true: the event was handled.</returns>
    private static bool Report(Action<int, int>? callback, ref WireReader body)
    {
        var first = body.ReadInt();
        callback?.Invoke(first, body.ReadInt());
        return true;
    }

    /// <summary>Tells the owner that the group of changes ended.</summary>
    /// <returns>Always true: the event was handled.</returns>
    private bool ReportDone()
    {
        Done?.Invoke();
        return true;
    }
}
