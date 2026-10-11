// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
using System.Windows.Input;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds what the ribbon controls share for their tooltips, their context menus, their focus cues and the placement of their key tips.</content>
internal static partial class RibbonHelper
{
    /// <summary>Gets whether the keyboard was the input device that was used last.</summary>
    /// <returns>True when the last input came from the keyboard.</returns>
    internal static bool IsKeyboardMostRecentInputDevice() => InputManager.Current.MostRecentInputDevice is KeyboardDevice;

    /// <summary>Gives a ribbon control the ribbon tooltip its tooltip properties describe, when no tooltip was set.</summary>
    /// <param name="d">The control.</param>
    /// <param name="value">The tooltip that was set.</param>
    /// <returns>The tooltip that was set, else a ribbon tooltip when any of the tooltip properties has content, else null.</returns>
    internal static object CoerceRibbonToolTip(DependencyObject d, object value)
    {
        if (value is not null)
        {
            return value;
        }

        var toolTip = new RibbonToolTip
        {
            Title = RibbonControlService.GetToolTipTitle(d),
            Description = RibbonControlService.GetToolTipDescription(d),
            ImageSource = RibbonControlService.GetToolTipImageSource(d),
            FooterTitle = RibbonControlService.GetToolTipFooterTitle(d),
            FooterDescription = RibbonControlService.GetToolTipFooterDescription(d),
            FooterImageSource = RibbonControlService.GetToolTipFooterImageSource(d),
        };
        return toolTip.HasHeader || toolTip.HasFooter ? toolTip : null;
    }

    /// <summary>Builds the tooltip of a ribbon control again when one of its tooltip properties changes.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    internal static void OnRibbonToolTipPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => d.CoerceValue(FrameworkElement.ToolTipProperty);

    /// <summary>Gives a ribbon control its default context menu when it has none of its own.</summary>
    /// <param name="d">The control.</param>
    /// <param name="baseValue">The context menu that was set.</param>
    /// <returns>The default context menu for the control when none was set and there is one, else the value itself.</returns>
    internal static object OnCoerceContextMenu(DependencyObject d, object baseValue)
    {
        var property = ContextMenuService.ContextMenuProperty;
        var usesDefault = PropertyHelper.IsPropertyTransferEnabled(d, property) &&
            DependencyPropertyHelper.GetValueSource(d, property).BaseValueSource == BaseValueSource.Default;
        return usesDefault ? RibbonContextMenu.ChooseContextMenu(d) ?? baseValue : baseValue;
    }

    /// <summary>Coerces the context menu of a ribbon control again when it changes.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    internal static void OnContextMenuChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        PropertyHelper.TransferProperty(d, ContextMenuService.ContextMenuProperty);

    /// <summary>Lets a ribbon control show that it has the keyboard focus when the keyboard was used last.</summary>
    /// <param name="d">The control.</param>
    internal static void EnableFocusVisual(DependencyObject d)
    {
        if (!IsKeyboardMostRecentInputDevice())
        {
            return;
        }

        RibbonControlService.SetShowKeyboardCues(d, true);
    }

    /// <summary>Stops a ribbon control from showing the keyboard focus.</summary>
    /// <param name="d">The control.</param>
    internal static void DisableFocusVisual(DependencyObject d) => RibbonControlService.SetShowKeyboardCues(d, false);

    /// <summary>Places a key tip the way the quick access toolbar shows it: its top at the middle of the control.</summary>
    /// <param name="e">The placement of the key tip.</param>
    internal static void SetDefaultQatKeyTipPlacement(ActivatingKeyTipEventArgs e)
    {
        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
    }

    /// <summary>Places the key tip of a button for the size the button is shown in.</summary>
    /// <param name="element">The button.</param>
    /// <param name="e">The placement of the key tip.</param>
    /// <param name="mediumPlacementTarget">The element the key tip is placed at when the button shows a small image beside its label.</param>
    internal static void SetKeyTipPlacementForButton(DependencyObject element, ActivatingKeyTipEventArgs e, UIElement mediumPlacementTarget)
    {
        if (RibbonControlService.GetIsInQuickAccessToolBar(element))
        {
            SetDefaultQatKeyTipPlacement(e);
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
        if (RibbonControlService.GetControlSizeDefinition(element) is not { } size)
        {
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom;
            return;
        }

        if (size.ImageSize == RibbonImageSize.Large && size.IsLabelVisible)
        {
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom;
            return;
        }

        if (size.ImageSize != RibbonImageSize.Small)
        {
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter;
        if (!size.IsLabelVisible)
        {
            return;
        }

        e.PlacementTarget = mediumPlacementTarget;
    }

    /// <summary>
    /// Places the key tip of a control that shows a box beside its label, such as a check box or a text box: below a large control,
    /// at the box otherwise, and at the middle in the quick access toolbar.
    /// </summary>
    /// <param name="element">The control.</param>
    /// <param name="e">The placement of the key tip.</param>
    /// <param name="nonLargePlacementTarget">The box the key tip is placed at when the control is not large.</param>
    internal static void SetKeyTipPlacementForTextBox(DependencyObject element, ActivatingKeyTipEventArgs e, UIElement nonLargePlacementTarget)
    {
        if (RibbonControlService.GetIsInQuickAccessToolBar(element))
        {
            SetDefaultQatKeyTipPlacement(e);
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
        if (RibbonControlService.GetControlSizeDefinition(element) is not { ImageSize: not RibbonImageSize.Large })
        {
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom;
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter;
        e.PlacementTarget = nonLargePlacementTarget;
    }

    /// <summary>Opens the dropdown of the group an element is in when the group is collapsed, so that the element is shown.</summary>
    /// <param name="fe">The element.</param>
    /// <param name="templateApplied">Whether the template of the element was applied.</param>
    internal static void OpenParentRibbonGroupDropDownSync(FrameworkElement fe, bool templateApplied)
    {
        if (!templateApplied)
        {
            _ = fe.ApplyTemplate();
        }

        var ribbonGroup = TreeHelper.FindAncestor(fe, static element => element is RibbonGroup) as RibbonGroup ?? TreeHelper.FindLogicalAncestor<RibbonGroup>(fe);
        if (ribbonGroup is not { IsCollapsed: true, IsDropDownOpen: false })
        {
            return;
        }

        ribbonGroup.IsDropDownOpen = true;
        fe.UpdateLayout();
    }

    /// <summary>Takes the keyboard focus from an element that has it within, and releases a mouse capture inside an element.</summary>
    /// <param name="targetCapture">The element whose subtree gives up the mouse capture, or null.</param>
    /// <param name="targetFocus">The element that gives up the keyboard focus, or null.</param>
    internal static void RestoreFocusAndCapture(UIElement targetCapture, UIElement targetFocus)
    {
        if (targetFocus is { IsKeyboardFocusWithin: true })
        {
            _ = Keyboard.Focus(null);
        }

        if (targetCapture is null || Mouse.Captured is null || !IsCaptureInSubtree(targetCapture))
        {
            return;
        }

        _ = Mouse.Capture(null);
    }

    /// <summary>Tells whether an element or one of its descendants has the mouse capture.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the capture is in the subtree of the element.</returns>
    internal static bool IsCaptureInSubtree(UIElement element) =>
        ReferenceEquals(Mouse.Captured, element) || IsAncestorOf(element, Mouse.Captured as DependencyObject);
}
