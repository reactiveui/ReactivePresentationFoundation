// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonDropDownHelper.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using MS.Internal;
using Microsoft.Windows.Controls;
using RPF.Presentation;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Holds the helpers of the drop down resizing of the ribbon controls.</summary>
internal static class RibbonDropDownHelper
{
    /// <summary>The gap Popup leaves between the top screen edge and itself.</summary>
    private const double TopScreenEdgeBuffer = 5.0;

    /// <summary>
    /// Converts a point of an element to desktop coordinates. The conversion of the element is relative to the root of its tree, which is no desktop
    /// position, so the position of the window or the popup that shows the tree is added.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="point">The point, in the coordinates of the element.</param>
    /// <returns>The point on the desktop.</returns>
    internal static Point PointToDesktop(UIElement element, Point point)
    {
        var local = element.PointToScreen(point);
        var origin = GetDesktopOrigin(element);
        return new(origin.X + local.X, origin.Y + local.Y);
    }

    /// <summary>Gives the presenter of the items a valid width and height, which the resizing adds to and subtracts from.</summary>
    /// <param name="itemsPresenter">The presenter of the items.</param>
    internal static void OnPopupResizeStarted(FrameworkElement itemsPresenter)
    {
        if (itemsPresenter is null)
        {
            return;
        }

        itemsPresenter.Width = itemsPresenter.ActualWidth;
        itemsPresenter.Height = itemsPresenter.ActualHeight;
    }

    /// <summary>Resizes the drop down by deltas, restricted by the edges of the screen and the minimum size of the items.</summary>
    /// <param name="area">The drop down: what may be resized, where it is and which space it can take.</param>
    /// <param name="horizontalDelta">The change of the width.</param>
    /// <param name="verticalDelta">The change of the height.</param>
    /// <returns>True when the width changed; as in WPF a change of only the height is not reported.</returns>
    internal static bool ResizePopup(in DropDownResizeArea area, double horizontalDelta, double verticalDelta)
    {
        if (area.ItemsPresenter is null)
        {
            return false;
        }

        var vertical = area.IsPositionedAbove ? -verticalDelta : verticalDelta;
        var horizontal = area.IsPositionedLeft ? -horizontalDelta : horizontalDelta;
        var popupRoot = area.PopupRoot;
        var rootBounds = new Rect(PointToDesktop(popupRoot, default), PointToDesktop(popupRoot, new(popupRoot.RenderSize.Width, popupRoot.RenderSize.Height)));
        vertical = RestrictVertically(rootBounds, area.ScreenBounds, area.IsPositionedAbove, vertical);
        horizontal = RestrictHorizontally(rootBounds, area.ScreenBounds, horizontal);
        return ResizePopupActual(area, area.ItemsPresenter.Width + horizontal, area.ItemsPresenter.Height + vertical);
    }

    /// <summary>Gets the bounds of the screen of an element, which a popup cannot leave.</summary>
    /// <param name="targetElement">The element.</param>
    /// <param name="popup">The popup that is resized.</param>
    /// <returns>The bounds: the work area for a menu item or a menu button, and an empty rectangle for other popups.</returns>
    internal static Rect GetScreenBounds(FrameworkElement targetElement, Popup popup)
    {
        // WPF restricts the popup of a menu item to the work area of its monitor, and the popup of a menu button to the whole monitor. RPF places a popup in
        // the work area of the host of its window, which is the only screen area it knows, so that is the area for both.
        return (targetElement, popup?.TemplatedParent) switch
        {
            (null, _) => Rect.Empty,
            (_, RibbonMenuItem or RibbonMenuButton) => (Window.GetWindow(targetElement)?.NativeHost as IPopupWindowHost)?.WorkArea ?? SystemParameters.WorkArea,
            _ => default,
        };
    }

    /// <summary>Clears the size and the placement a resizing gave to a drop down.</summary>
    /// <param name="itemsPresenter">The presenter of the items.</param>
    /// <param name="popup">The popup.</param>
    internal static void ClearLocalValues(FrameworkElement itemsPresenter, Popup popup)
    {
        if (itemsPresenter is not null)
        {
            itemsPresenter.ClearValue(FrameworkElement.HeightProperty);
            itemsPresenter.ClearValue(FrameworkElement.WidthProperty);
        }

        if (popup is null)
        {
            return;
        }

        popup.ClearValue(Popup.PlacementProperty);
        popup.ClearValue(Popup.VerticalOffsetProperty);
        popup.ClearValue(Popup.HorizontalOffsetProperty);
    }

    /// <summary>Gets the smallest size of a drop down that shows its items.</summary>
    /// <param name="itemsHost">The panel of the items.</param>
    /// <param name="popup">The popup.</param>
    /// <param name="borderThickness">The thickness of the border around the items.</param>
    /// <returns>The size.</returns>
    internal static Size GetMinDropDownSize(RibbonMenuItemsPanel itemsHost, Popup popup, Thickness borderThickness)
    {
        if (itemsHost is null)
        {
            return default;
        }

        var minSize = itemsHost.CachedAutoSize;
        var popupMinWidth = popup?.Child is FrameworkElement popupChild ? popupChild.MinWidth : 0;
        if (DoubleUtil.GreaterThan(popupMinWidth, minSize.Width))
        {
            minSize.Width = popupMinWidth - (borderThickness.Left + borderThickness.Right);
        }

        return minSize;
    }

    /// <summary>Gets the desktop position of the origin of the tree an element is in: the position of its popup, or of its window.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The position, or the origin when it is not known.</returns>
    private static Point GetDesktopOrigin(UIElement element)
    {
        if (TreeHelper.FindAncestor(element, static d => d is Popup) is Popup { PresentationBounds.IsEmpty: false } popup)
        {
            return popup.PresentationBounds.TopLeft;
        }

        return Window.GetWindow(element)?.NativeHost is IPopupWindowHost { CoordinateSpace: not PopupCoordinateSpace.OwnerClient } host ? host.ClientOrigin : default;
    }

    /// <summary>Restricts a vertical change so that the popup does not go beyond the top or bottom edge of the screen.</summary>
    /// <param name="rootBounds">The bounds of the root of the popup on the screen.</param>
    /// <param name="screenBounds">The bounds of the screen.</param>
    /// <param name="isDropDownPositionedAbove">Whether the drop down is above its target.</param>
    /// <param name="verticalDelta">The change.</param>
    /// <returns>The restricted change.</returns>
    private static double RestrictVertically(Rect rootBounds, Rect screenBounds, bool isDropDownPositionedAbove, double verticalDelta)
    {
        if (isDropDownPositionedAbove)
        {
            if (DoubleUtil.LessThanOrClose(rootBounds.Top, screenBounds.Top + TopScreenEdgeBuffer) && DoubleUtil.GreaterThanOrClose(verticalDelta, 0))
            {
                return 0;
            }

            return DoubleUtil.LessThanOrClose(rootBounds.Top - verticalDelta, screenBounds.Top + TopScreenEdgeBuffer) ? rootBounds.Top - TopScreenEdgeBuffer : verticalDelta;
        }

        if (DoubleUtil.GreaterThanOrClose(rootBounds.Bottom, screenBounds.Bottom) && DoubleUtil.GreaterThanOrClose(verticalDelta, 0))
        {
            return 0;
        }

        return DoubleUtil.GreaterThanOrClose(rootBounds.Bottom + verticalDelta, screenBounds.Bottom) ? screenBounds.Bottom - rootBounds.Bottom : verticalDelta;
    }

    /// <summary>Restricts a horizontal change so that the popup does not go beyond the left or right edge of the screen.</summary>
    /// <param name="rootBounds">The bounds of the root of the popup on the screen.</param>
    /// <param name="screenBounds">The bounds of the screen.</param>
    /// <param name="horizontalDelta">The change.</param>
    /// <returns>The restricted change.</returns>
    private static double RestrictHorizontally(Rect rootBounds, Rect screenBounds, double horizontalDelta)
    {
        var delta = horizontalDelta;
        if (DoubleUtil.GreaterThanOrClose(rootBounds.Right, screenBounds.Right) && DoubleUtil.GreaterThanOrClose(delta, 0))
        {
            delta = 0;
        }
        else if (DoubleUtil.GreaterThanOrClose(rootBounds.Right + horizontalDelta, screenBounds.Right))
        {
            delta = screenBounds.Right - rootBounds.Right;
        }

        if (DoubleUtil.LessThanOrClose(rootBounds.Left, screenBounds.Left) && DoubleUtil.GreaterThanOrClose(delta, 0))
        {
            return 0;
        }

        return DoubleUtil.LessThanOrClose(rootBounds.Left - horizontalDelta, screenBounds.Left) ? rootBounds.Left - screenBounds.Left : delta;
    }

    /// <summary>Applies a new size to the presenter of the items when it can show the items.</summary>
    /// <param name="area">The drop down.</param>
    /// <param name="newWidth">The new width.</param>
    /// <param name="newHeight">The new height.</param>
    /// <returns>True when the width changed; as in WPF a change of only the height is not reported.</returns>
    private static bool ResizePopupActual(in DropDownResizeArea area, double newWidth, double newHeight)
    {
        var result = false;
        if (area.CanUserResizeHorizontally && DoubleUtil.GreaterThanOrClose(newWidth, 0) && DoubleUtil.LessThanOrClose(area.MinDropDownSize.Width, newWidth))
        {
            area.ItemsPresenter.Width = newWidth;
            result = true;
        }

        if (area.CanUserResizeVertically && DoubleUtil.GreaterThanOrClose(newHeight, 0) && DoubleUtil.LessThanOrClose(area.MinDropDownSize.Height, newHeight))
        {
            area.ItemsPresenter.Height = newHeight;
        }

        return result;
    }
}
