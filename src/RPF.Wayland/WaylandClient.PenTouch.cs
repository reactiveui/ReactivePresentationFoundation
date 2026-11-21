// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Connects the tablet tools and the touch screen of the seat to the windows.</summary>
internal sealed partial class WaylandClient
{
    /// <summary>The tablet tools that were announced.</summary>
    private readonly List<ZwpTabletToolV2> _tools = [];

    /// <summary>The contacts of the touch screen that are down; it turns the events of a frame into samples for the windows.</summary>
    private WaylandTouchState? _touchState;

    /// <summary>The tablet manager, bound when the compositor offers it.</summary>
    private ZwpTabletManagerV2? _tabletManager;

    /// <summary>The tablet seat of the current seat.</summary>
    private ZwpTabletSeatV2? _tabletSeat;

    /// <summary>The touch screen associated with the current seat capability.</summary>
    private WlTouch? _touch;

    /// <summary>Gets the state of the touch contacts, which is created when the first touch screen appears.</summary>
    private WaylandTouchState TouchState => _touchState ??= new(EmitTouch);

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

        TouchState.Cancel();
        _touch.Release(_seatVersion);
        _touch = null;
    }

    /// <summary>Wires the events of the touch screen to the windows.</summary>
    /// <param name="touch">The touch screen.</param>
    private void ConnectTouch(WlTouch touch)
    {
        touch.Down = TouchState.Down;
        touch.Motion = TouchState.Motion;
        touch.Up = TouchState.Up;
        touch.Canceled = TouchState.Cancel;
        touch.FrameEnded = TouchState.Frame;
        touch.ShapeChanged = TouchState.Shape;
        touch.OrientationChanged = TouchState.Orientation;
    }

    /// <summary>Hands a touch sample to the window of the surface the contact started on.</summary>
    /// <param name="sample">The sample.</param>
    private void EmitTouch(WaylandTouchSample sample) =>
        _windows.GetValueOrDefault(sample.Surface)?.OnTouch(sample.Kind, sample.Id, sample.X, sample.Y, sample.Width, sample.Height);
}
