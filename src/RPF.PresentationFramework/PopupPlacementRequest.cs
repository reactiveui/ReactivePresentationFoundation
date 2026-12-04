// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Describes where a popup goes and what is around it.</summary>
/// <param name="Mode">The placement mode.</param>
/// <param name="Target">The points of the placement rectangle in screen coordinates.</param>
/// <param name="Child">The points of the child in the space of the popup.</param>
/// <param name="ChildSize">The size of the popup.</param>
/// <param name="Screen">The screen the popup has to fit in, or null when the compositor constrains the popup.</param>
/// <param name="Options">How the popup is shown and how the desktop is set up.</param>
/// <param name="Custom">The candidates of the callback of a custom placement.</param>
/// <param name="Previous">The position the popup had, which stays when no candidate exists.</param>
internal readonly record struct PopupPlacementRequest(
    PlacementMode Mode,
    PopupInterestPoints Target,
    PopupInterestPoints Child,
    Size ChildSize,
    Rect? Screen,
    PopupPlacementOptions Options,
    CustomPopupPlacement[]? Custom,
    Point Previous)
{
    /// <summary>Gets whether the popup is drawn in a transparent window, which can be nudged along an axis that is not aligned with the screen.</summary>
    internal bool IsTransparent => (Options & PopupPlacementOptions.Transparent) != 0;

    /// <summary>Gets whether menus drop right aligned.</summary>
    internal bool DropFromRight => (Options & PopupPlacementOptions.DropFromRight) != 0;

    /// <summary>Gets whether a popup higher up the chain had to drop the other way.</summary>
    internal bool DropOpposite => (Options & PopupPlacementOptions.DropOpposite) != 0;
}
