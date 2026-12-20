// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Keeps the buffer that a caller committed with <see cref="CommitFrame"/> while a subsurface is hidden, so that showing the subsurface attaches it again.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>The buffer of the caller that the surface shows, or null when it shows a shared memory frame or nothing.</summary>
    private WlBuffer? _shownBuffer;

    /// <summary>The width of <see cref="_shownBuffer"/> in buffer pixels.</summary>
    private int _shownBufferWidth;

    /// <summary>The height of <see cref="_shownBuffer"/> in buffer pixels.</summary>
    private int _shownBufferHeight;

    /// <summary>The buffer of the caller that is kept while the subsurface is hidden, or null.</summary>
    private WlBuffer? _keptBuffer;

    /// <summary>The width of <see cref="_keptBuffer"/> in buffer pixels.</summary>
    private int _keptBufferWidth;

    /// <summary>The height of <see cref="_keptBuffer"/> in buffer pixels.</summary>
    private int _keptBufferHeight;

    /// <summary>Attaches a buffer, or keeps it while the subsurface is hidden, and commits the surface.</summary>
    /// <param name="buffer">The ready-to-display buffer.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="external">Whether the buffer belongs to the caller rather than to the shared memory frames of the window.</param>
    private void CommitBuffer(WlBuffer buffer, int width, int height, bool external)
    {
        ApplyScale();
        if (_subsurfaceShown)
        {
            _surface.Attach(buffer);
            _surface.DamageBuffer(0, 0, width, height);
            TrackShownBuffer(external ? buffer : null, width, height);
        }
        else
        {
            _surface.Attach(null);
            KeepHiddenBuffer(buffer, width, height);
        }

        _surface.Commit();
        RetirePresentedRequests(width, height);
        _client.Connection.Flush();
    }

    /// <summary>Records the buffer that a commit attached while the surface is shown.</summary>
    /// <param name="buffer">The buffer of the caller, or null for a shared memory frame.</param>
    /// <param name="width">The width in buffer pixels.</param>
    /// <param name="height">The height in buffer pixels.</param>
    private void TrackShownBuffer(WlBuffer? buffer, int width, int height)
    {
        _shownBuffer = buffer;
        _shownBufferWidth = width;
        _shownBufferHeight = height;
    }

    /// <summary>Keeps a buffer that was committed while the subsurface is hidden and was not attached.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="width">The width in buffer pixels.</param>
    /// <param name="height">The height in buffer pixels.</param>
    private void KeepHiddenBuffer(WlBuffer buffer, int width, int height) => KeepBuffer(buffer, width, height, attached: false);

    /// <summary>Keeps the buffer of the caller that the surface shows when the subsurface is hidden.</summary>
    /// <returns>Whether a buffer of the caller was shown and is kept; otherwise the shared memory frame is kept.</returns>
    private bool KeepShownBuffer()
    {
        var buffer = _shownBuffer;
        _shownBuffer = null;
        if (buffer is null || buffer.IsDestroyed)
        {
            return false;
        }

        KeepBuffer(buffer, _shownBufferWidth, _shownBufferHeight, attached: true);
        return true;
    }

    /// <summary>Attaches the kept buffer again, when the subsurface is shown.</summary>
    /// <returns>Whether a kept buffer was attached; false when none was kept or its owner destroyed it.</returns>
    private bool ShowKeptBuffer()
    {
        if (_keptBuffer is not { } buffer)
        {
            return false;
        }

        _keptBuffer = null;
        if (buffer.IsDestroyed)
        {
            return false;
        }

        buffer.EndHold(attachAgain: true);
        CommitBuffer(buffer, _keptBufferWidth, _keptBufferHeight, external: true);
        return true;
    }

    /// <summary>Gives the kept buffer back to its owner, because a newer frame replaced it.</summary>
    private void ReleaseKeptBuffer()
    {
        if (_keptBuffer is not { } buffer)
        {
            return;
        }

        _keptBuffer = null;
        if (!buffer.IsDestroyed)
        {
            buffer.EndHold(attachAgain: false);
        }
    }

    /// <summary>Gives the kept buffer back to its owner and forgets the shown buffer, when the window closes.</summary>
    private void ForgetKeptBuffers()
    {
        ReleaseKeptBuffer();
        _shownBuffer = null;
    }

    /// <summary>Keeps a buffer in place of the kept frame and holds back its release, so that its owner does not draw into it.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="width">The width in buffer pixels.</param>
    /// <param name="height">The height in buffer pixels.</param>
    /// <param name="attached">Whether the compositor holds the buffer and will release it.</param>
    private void KeepBuffer(WlBuffer buffer, int width, int height, bool attached)
    {
        if (!ReferenceEquals(_keptBuffer, buffer))
        {
            ReleaseKeptBuffer();
        }

        _keptBuffer = buffer;
        _keptBufferWidth = width;
        _keptBufferHeight = height;
        buffer.Hold(attached);

        // The kept buffer is newer than a kept shared memory frame.
        _hiddenFrameWidth = 0;
        _hiddenFrameHeight = 0;
    }
}
