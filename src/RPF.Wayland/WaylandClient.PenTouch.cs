// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Connects the tablet tools and the touch screen of the seat to the windows.</summary>
internal sealed partial class WaylandClient
{
    /// <summary>The tablet tools that were announced.</summary>
    private readonly List<ZwpTabletToolV2> _tools = [];

    /// <summary>The surface each contact that is down started on and its latest position, by contact id.</summary>
    private readonly Dictionary<int, (uint Surface, double X, double Y)> _touchContacts = [];

    /// <summary>The tablet manager, bound when the compositor offers it.</summary>
    private ZwpTabletManagerV2? _tabletManager;

    /// <summary>The tablet seat of the current seat.</summary>
    private ZwpTabletSeatV2? _tabletSeat;

    /// <summary>The touch screen associated with the current seat capability.</summary>
    private WlTouch? _touch;

    /// <summary>Binds the tablet protocol for a seat when the compositor offers it.</summary>
    /// <param name="seat">The seat.</param>
    private void ConnectTablets(WlSeat seat)
    {
        if (_tabletManager is null && TryBindGlobal("zwp_tablet_manager_v2"u8, ZwpTabletManagerV2.InterfaceName, 1, static c => new ZwpTabletManagerV2(c), out var manager))
        {
            _tabletManager = manager;
        }

        if (_tabletManager is null)
        {
            return;
        }

        _tabletSeat = _tabletManager.GetTabletSeat(seat);
        _tabletSeat.ToolAdded = ConnectTool;
    }

    /// <summary>Retires the tablet tools of the seat.</summary>
    private void RetireTablets()
    {
        foreach (var tool in _tools)
        {
            tool.Release();
        }

        _tools.Clear();
        _tabletSeat?.Release();
        _tabletSeat = null;
    }

    /// <summary>Wires the events of a tablet tool to the window it is over.</summary>
    /// <param name="tool">The tool.</param>
    private void ConnectTool(ZwpTabletToolV2 tool)
    {
        _tools.Add(tool);
        var surface = NoSurface;
        var state = new WaylandPenState(sample => _windows.GetValueOrDefault(surface)?.OnPenSample(sample, tool.Id));
        tool.TypeReported = state.SetType;
        tool.ProximityEntered = entered =>
        {
            surface = entered;
            state.ProximityIn();
        };
        tool.ProximityLeft = state.ProximityOut;
        tool.Down = state.Down;
        tool.Up = state.Up;
        tool.Moved = state.Move;
        tool.PressureChanged = state.SetPressure;
        tool.Tilted = state.SetTilt;
        tool.ButtonChanged = state.SetButton;
        tool.FrameEnded = state.Frame;
        tool.Removed = () => _ = _tools.Remove(tool);
    }

    /// <summary>Requests or releases the touch screen to match the capabilities of the seat.</summary>
    /// <param name="seat">The seat.</param>
    /// <param name="capabilities">The capability bits.</param>
    private void ReconcileTouch(WlSeat seat, uint capabilities)
    {
        if ((capabilities & WlSeat.TouchCapability) != 0 && _touch is null)
        {
            _touch = seat.GetTouch();
            ConnectTouch(_touch);
            return;
        }

        if ((capabilities & WlSeat.TouchCapability) != 0 || _touch is null)
        {
            return;
        }

        OnTouchCanceled();
        _touch.Release(_seatVersion);
        _touch = null;
    }

    /// <summary>Wires the events of the touch screen to the windows.</summary>
    /// <param name="touch">The touch screen.</param>
    private void ConnectTouch(WlTouch touch)
    {
        touch.Down = OnTouchDown;
        touch.Motion = OnTouchMotion;
        touch.Up = OnTouchUp;
        touch.Canceled = OnTouchCanceled;
    }

    /// <summary>Gets the window a touch contact started on.</summary>
    /// <param name="id">The contact id.</param>
    /// <returns>The window, or null.</returns>
    private WaylandWindow? TouchWindow(int id) => _touchContacts.TryGetValue(id, out var contact) ? _windows.GetValueOrDefault(contact.Surface) : null;

    /// <summary>Routes a new contact to the window of its surface.</summary>
    /// <param name="id">The contact id.</param>
    /// <param name="surface">The surface id.</param>
    /// <param name="x">The x position in surface units.</param>
    /// <param name="y">The y position in surface units.</param>
    private void OnTouchDown(int id, uint surface, double x, double y)
    {
        _touchContacts[id] = (surface, x, y);
        TouchWindow(id)?.OnTouch(InputPacket.PointerPressed, id, x, y);
    }

    /// <summary>Routes the motion of a contact to the window it started on.</summary>
    /// <param name="id">The contact id.</param>
    /// <param name="x">The x position in surface units.</param>
    /// <param name="y">The y position in surface units.</param>
    private void OnTouchMotion(int id, double x, double y)
    {
        if (!_touchContacts.TryGetValue(id, out var contact))
        {
            return;
        }

        _touchContacts[id] = (contact.Surface, x, y);
        TouchWindow(id)?.OnTouch(InputPacket.PointerMoved, id, x, y);
    }

    /// <summary>Routes the end of a contact to the window it started on.</summary>
    /// <param name="id">The contact id.</param>
    private void OnTouchUp(int id)
    {
        if (!_touchContacts.TryGetValue(id, out var contact))
        {
            return;
        }

        TouchWindow(id)?.OnTouch(InputPacket.PointerReleased, id, contact.X, contact.Y);
        _ = _touchContacts.Remove(id);
    }

    /// <summary>Cancels every contact that is down.</summary>
    private void OnTouchCanceled()
    {
        foreach (var contact in _touchContacts)
        {
            _windows.GetValueOrDefault(contact.Value.Surface)?.OnTouch(InputPacket.PointerCanceled, contact.Key, contact.Value.X, contact.Value.Y);
        }

        _touchContacts.Clear();
    }
}
