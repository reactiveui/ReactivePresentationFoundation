// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Pixel content a surface can show (wl_buffer).</summary>
internal sealed class WlBuffer : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The release event opcode.</summary>
    private const int ReleaseEvent = 0;

    /// <summary>Whether a release is held back from <see cref="Released"/> while a window keeps the buffer to show it again.</summary>
    private bool _holdsRelease;

    /// <summary>Whether the buffer was released while the release was held back.</summary>
    private bool _releaseHeld;

    /// <summary>Initializes a new instance of the <see cref="WlBuffer"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlBuffer(WaylandConnection connection)
        : this(connection, connection.AllocateId())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="WlBuffer"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    /// <param name="id">The assigned object id.</param>
    internal WlBuffer(WaylandConnection connection, uint id)
        : base(connection, id)
    {
    }

    /// <summary>Gets or sets the handler called when the compositor no longer reads the buffer.</summary>
    internal Action? Released { get; set; }

    /// <summary>Gets a value indicating whether the buffer was destroyed.</summary>
    internal bool IsDestroyed { get; private set; }

    /// <summary>Destroys the buffer.</summary>
    internal void Destroy()
    {
        IsDestroyed = true;
        _holdsRelease = false;
        _releaseHeld = false;
        var writer = Request(DestroyRequest);
        writer.End();
        if (Id >= WaylandConnection.FirstServerId)
        {
            Connection.Unregister(Id);
        }
    }

    /// <summary>
    /// Keeps the buffer for a window that shows it again later: its owner is not told about a release, so it does not draw into the buffer meanwhile.
    /// </summary>
    /// <param name="attached">Whether the compositor holds the buffer and will release it; false for a buffer that was never attached.</param>
    internal void Hold(bool attached)
    {
        _holdsRelease = true;
        _releaseHeld = !attached;
    }

    /// <summary>Ends <see cref="Hold"/>.</summary>
    /// <param name="attachAgain">Whether the buffer is attached again, so the compositor holds it once more; otherwise a held release is passed to the owner now.</param>
    internal void EndHold(bool attachAgain)
    {
        var held = _releaseHeld;
        _holdsRelease = false;
        _releaseHeld = false;
        if (held && !attachAgain)
        {
            Released?.Invoke();
        }
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode != ReleaseEvent)
        {
            return;
        }

        if (_holdsRelease)
        {
            _releaseHeld = true;
            return;
        }

        Released?.Invoke();
    }
}
