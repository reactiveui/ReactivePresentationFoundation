// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>What a popup learned about the screen and the child while it measured the child: the placement it is placed by and the size it takes there.</summary>
/// <param name="Mode">The placement mode the popup is placed by.</param>
/// <param name="Reference">The placement target or the element the popup sits in.</param>
/// <param name="Target">The points of the placement rectangle in the coordinates of the host.</param>
/// <param name="Area">The bounds of the screen the popup stays on; empty when the host places surfaces itself.</param>
/// <param name="Size">The size of the surface.</param>
internal readonly record struct PopupSurfaceFit(PlacementMode Mode, UIElement? Reference, PopupInterestPoints Target, Rect Area, Size Size);
