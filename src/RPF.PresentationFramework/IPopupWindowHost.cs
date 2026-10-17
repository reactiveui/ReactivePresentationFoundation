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

    /// <summary>Positions and sizes a borderless transient surface without activating it unless requested.</summary>
    /// <param name="bounds">The client rectangle in the host's <see cref="CoordinateSpace"/>.</param>
    /// <param name="activate">Whether the surface should receive native activation.</param>
    void ConfigurePopup(Rect bounds, bool activate);
}
