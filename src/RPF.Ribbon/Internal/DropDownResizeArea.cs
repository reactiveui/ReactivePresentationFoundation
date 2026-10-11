// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Describes a drop down that the user resizes: what may be resized, where it is and which space it can take.</summary>
/// <param name="ItemsPresenter">The presenter of the items, whose size is changed.</param>
/// <param name="MinDropDownSize">The smallest size that shows the items.</param>
/// <param name="CanUserResizeHorizontally">Whether the width may change.</param>
/// <param name="CanUserResizeVertically">Whether the height may change.</param>
/// <param name="IsPositionedLeft">Whether the drop down is to the left of its target.</param>
/// <param name="IsPositionedAbove">Whether the drop down is above its target.</param>
/// <param name="ScreenBounds">The bounds of the screen the drop down is on.</param>
/// <param name="PopupRoot">The root of the popup.</param>
internal readonly record struct DropDownResizeArea(
    FrameworkElement ItemsPresenter,
    Size MinDropDownSize,
    bool CanUserResizeHorizontally,
    bool CanUserResizeVertically,
    bool IsPositionedLeft,
    bool IsPositionedAbove,
    Rect ScreenBounds,
    UIElement PopupRoot);
