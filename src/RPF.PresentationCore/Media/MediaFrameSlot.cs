// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Protects one current lease; replacement releases only the slot's reference.</summary>
internal sealed class MediaFrameSlot : IDisposable
{
    /// <summary>Protects current-frame reference ownership.</summary>
    private readonly MediaFrameLock _gate = new();

    /// <summary>The slot-owned current frame reference.</summary>
    private IMediaFrameLease? _current;

    /// <summary>Whether mutable controller ownership was released.</summary>
    private bool _disposed;

    /// <inheritdoc/>
    public void Dispose()
    {
        IMediaFrameLease? previous;
        lock (_gate)
        {
            _disposed = true;
            previous = _current;
            _current = null;
        }

        previous?.Dispose();
    }

    /// <summary>Retains the current immutable allocation for one renderer.</summary>
    /// <returns>A render lease, or null.</returns>
    internal IMediaFrameLease? Acquire()
    {
        lock (_gate)
        {
            return _current?.Retain();
        }
    }

    /// <summary>Takes ownership of a replacement, even after slot disposal.</summary>
    /// <param name="next">The replacement lease.</param>
    internal void Replace(IMediaFrameLease? next)
    {
        IMediaFrameLease? previous;
        bool rejected;
        lock (_gate)
        {
            previous = _current;
            rejected = _disposed;
            _current = rejected ? null : next;
        }

        previous?.Dispose();
        if (!rejected)
        {
            return;
        }

        next?.Dispose();
    }
}
