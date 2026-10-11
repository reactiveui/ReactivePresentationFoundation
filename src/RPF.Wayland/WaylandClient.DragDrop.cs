// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>Holds the drag and drop channel of the seat of the client.</summary>
internal sealed partial class WaylandClient
{
    /// <summary>The drag and drop channel of the seat, or null when it was not requested or the compositor offers none.</summary>
    private WaylandDragDrop? _dragDrop;

    /// <summary>Whether the drag and drop channel was requested for the current seat.</summary>
    private bool _dragDropCreated;

    /// <summary>Gets the drag and drop channel of the seat, or null when the compositor offers no data device.</summary>
    /// <returns>The drag and drop channel.</returns>
    internal WaylandDragDrop? GetDragDrop()
    {
        if (_dragDropCreated)
        {
            return _dragDrop;
        }

        _dragDropCreated = true;
        var seat = Seat;
        var dragDrop = WaylandDragDrop.TryCreate(this);
        if (!ReferenceEquals(seat, Seat))
        {
            dragDrop?.Retire();
            return null;
        }

        _dragDrop = dragDrop;
        return _dragDrop;
    }

    /// <summary>Retires the drag and drop channel with the seat it belongs to.</summary>
    private void RetireDragDrop()
    {
        _dragDrop?.Retire();
        _dragDrop = null;
        _dragDropCreated = false;
    }
}
