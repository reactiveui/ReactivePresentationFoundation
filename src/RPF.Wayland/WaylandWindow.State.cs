// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Minimizes, maximizes and moves the toplevel window through the compositor.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>Gets a value indicating whether the compositor reported the maximized state in its last configure.</summary>
    internal bool IsMaximized { get; private set; }

    /// <summary>Gets a value indicating whether the window was minimized by a request and not activated since.</summary>
    /// <remarks>The protocol reports no minimized state, so this is inferred from the request and the next activation.</remarks>
    internal bool IsMinimized { get; private set; }

    /// <summary>Asks the compositor to maximize or restore the window.</summary>
    /// <param name="maximized">Whether the window should be maximized.</param>
    internal void SetMaximized(bool maximized)
    {
        if (_toplevel is null || !IsOpen)
        {
            return;
        }

        if (maximized)
        {
            _toplevel.SetMaximized();
        }
        else
        {
            _toplevel.UnsetMaximized();
        }

        IsMinimized = false;
    }

    /// <summary>Asks the compositor to minimize the window.</summary>
    internal void Minimize()
    {
        if (_toplevel is null || !IsOpen)
        {
            return;
        }

        _toplevel.SetMinimized();
        IsMinimized = true;
    }

    /// <summary>Starts an interactive resize with the pointer press that is in progress.</summary>
    /// <param name="edges">The xdg_toplevel resize_edge value of the edge or corner.</param>
    /// <returns>Whether the compositor was asked to resize the window.</returns>
    internal bool BeginResize(uint edges)
    {
        if (_toplevel is null || !IsOpen || _client.Seat is not { } seat || _client.Connection.InputSerial == 0)
        {
            return false;
        }

        _toplevel.Resize(seat, _client.Connection.InputSerial, edges);
        return true;
    }

    /// <summary>Starts an interactive move with the pointer press that is in progress.</summary>
    /// <returns>Whether the compositor was asked to move the window.</returns>
    internal bool BeginMove()
    {
        if (_toplevel is null || !IsOpen || _client.Seat is not { } seat || _client.Connection.InputSerial == 0)
        {
            return false;
        }

        _toplevel.Move(seat, _client.Connection.InputSerial);
        return true;
    }
}
