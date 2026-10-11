// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Supplies desktop coordinates and positions a transient presentation surface.</summary>
public interface IPopupWindowHost : IWindowHost
{
    /// <summary>Gets the coordinate space accepted by <see cref="ConfigurePopup"/>.</summary>
    PopupCoordinateSpace CoordinateSpace => PopupCoordinateSpace.Screen;

    /// <summary>Gets the client origin in screen coordinates using logical presentation units.</summary>
    Point ClientOrigin { get; }

    /// <summary>Gets the usable screen rectangle in logical presentation units.</summary>
    Rect WorkArea { get; }

    /// <summary>Finds the monitor that holds most of a rectangle in screen coordinates, or the one nearest to it.</summary>
    /// <param name="area">The rectangle in the coordinates of <see cref="ClientOrigin"/>; a rectangle without extent stands for a point.</param>
    /// <param name="monitor">The whole rectangle of the monitor in logical presentation units.</param>
    /// <param name="workArea">The rectangle of the monitor that task bars and docks leave free.</param>
    /// <returns>True when the host knows the monitors; a host that does not has only <see cref="WorkArea"/>, which popups use instead.</returns>
    bool TryGetMonitor(Rect area, out Rect monitor, out Rect workArea)
    {
        monitor = default;
        workArea = default;
        return false;
    }

    /// <summary>Reads the size of the mouse cursor, which popups placed at the mouse leave free.</summary>
    /// <param name="size">The size of the part of the cursor image that is drawn, in logical presentation units.</param>
    /// <param name="hotSpot">The position of the hot spot relative to the top left corner of that part.</param>
    /// <returns>True when the platform reports the cursor; popups then assume a cursor of sixteen units without a hot spot offset.</returns>
    bool TryGetCursorSize(out Size size, out Point hotSpot)
    {
        size = default;
        hotSpot = default;
        return false;
    }

    /// <summary>Reads the position of the mouse pointer from the system, which popups placed at the mouse use when no pointer movement has been reported.</summary>
    /// <param name="position">The position in the coordinates of <see cref="ClientOrigin"/>.</param>
    /// <returns>True when the platform reports the pointer. This member is an additive RPF extension; WPF reads the system cursor position.</returns>
    bool TryGetPointerPosition(out Point position)
    {
        position = default;
        return false;
    }

    /// <summary>Positions and sizes a borderless transient surface without activating it unless requested.</summary>
    /// <param name="bounds">The client rectangle in the host's <see cref="CoordinateSpace"/>.</param>
    /// <param name="activate">Whether the surface should receive native activation.</param>
    void ConfigurePopup(Rect bounds, bool activate);
}
