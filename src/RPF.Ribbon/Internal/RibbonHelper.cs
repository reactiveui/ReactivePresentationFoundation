// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Holds the behavior the ribbon controls share. The members are ported with the controls that use them.</summary>
internal static partial class RibbonHelper
{
    /// <summary>Adds a routed event handler to an element of any kind that raises routed events; other objects are left alone.</summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The event.</param>
    /// <param name="handler">The handler.</param>
    internal static void AddHandler(DependencyObject element, RoutedEvent routedEvent, Delegate handler)
    {
        if (element is UIElement uiElement)
        {
            uiElement.AddHandler(routedEvent, handler);
        }
        else if (element is ContentElement contentElement)
        {
            contentElement.AddHandler(routedEvent, handler);
        }
        else
        {
            (element as UIElement3D)?.AddHandler(routedEvent, handler);
        }
    }

    /// <summary>Removes a routed event handler from an element of any kind that raises routed events; other objects are left alone.</summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The event.</param>
    /// <param name="handler">The handler.</param>
    internal static void RemoveHandler(DependencyObject element, RoutedEvent routedEvent, Delegate handler)
    {
        if (element is UIElement uiElement)
        {
            uiElement.RemoveHandler(routedEvent, handler);
        }
        else if (element is ContentElement contentElement)
        {
            contentElement.RemoveHandler(routedEvent, handler);
        }
        else
        {
            (element as UIElement3D)?.RemoveHandler(routedEvent, handler);
        }
    }

    /// <summary>Coerces the identifier of a control in the quick access toolbar again when its command changes.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    internal static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => d.CoerceValue(RibbonControlService.QuickAccessToolBarIdProperty);

    /// <summary>Gives a control with a command, but without an identifier for the quick access toolbar, its command as the identifier.</summary>
    /// <param name="d">The control.</param>
    /// <param name="baseValue">The identifier that was set.</param>
    /// <returns>The identifier, or the command of the control when none was set.</returns>
    internal static object OnCoerceQuickAccessToolBarId(DependencyObject d, object baseValue) => baseValue is null && d is ICommandSource source ? source.Command : baseValue;

    /// <summary>Chooses the context menu of a control again when it enters or leaves the quick access toolbar.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    internal static void OnIsInQATChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => PropertyHelper.TransferProperty(d, ContextMenuService.ContextMenuProperty);

    /// <summary>Keeps a part of a control template out of the quick access toolbar unless something said otherwise: only the whole control is added.</summary>
    /// <param name="d">The element.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>False for a template part that nothing set the value on, during a transfer; otherwise the value.</returns>
    internal static object OnCoerceCanAddToQuickAccessToolBarDirectly(DependencyObject d, object baseValue)
    {
        var property = RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty;
        var isTemplatePart = d is FrameworkElement { TemplatedParent: not null and not ContentPresenter };
        return isTemplatePart && PropertyHelper.IsPropertyTransferEnabled(d, property) && PropertyHelper.IsDefaultValue(d, property) ? false : baseValue;
    }

    /// <summary>Transfers the flag and the context menu of an element again when the flag changes.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change.</param>
    internal static void OnCanAddToQuickAccessToolBarDirectlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        PropertyHelper.TransferProperty(d, RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);
        PropertyHelper.TransferProperty(d, ContextMenuService.ContextMenuProperty);
    }

    /// <summary>
    /// Hands the settings a ribbon control gets from its place in the ribbon down to the element that presents it. They are not inherited
    /// properties, because the value a child gets depends on the child: in the quick access toolbar it takes the size it defines for that place.
    /// </summary>
    /// <param name="parent">The element that has the settings.</param>
    /// <param name="child">The element that gets them.</param>
    internal static void TransferPseudoInheritedProperties(DependencyObject parent, DependencyObject child)
    {
        if (RibbonControlService.GetIsInQuickAccessToolBar(parent))
        {
            RibbonControlService.SetIsInQuickAccessToolBar(child, true);
            RibbonControlService.SetControlSizeDefinition(child, RibbonControlService.GetQuickAccessToolBarControlSizeDefinition(child));
            return;
        }

        if (RibbonControlService.GetIsInControlGroup(parent))
        {
            RibbonControlService.SetIsInControlGroup(child, true);
        }

        if (RibbonControlService.GetControlSizeDefinition(parent) is not { } controlSizeDefinition)
        {
            return;
        }

        RibbonControlService.SetControlSizeDefinition(child, controlSizeDefinition);
    }

    /// <summary>Takes back the settings an element was handed down.</summary>
    /// <param name="child">The element; null when there is none.</param>
    internal static void ClearPseudoInheritedProperties(DependencyObject child)
    {
        if (child is null)
        {
            return;
        }

        child.ClearValue(RibbonControlService.IsInQuickAccessToolBarPropertyKey);
        child.ClearValue(RibbonControlService.IsInControlGroupPropertyKey);
        child.ClearValue(RibbonControlService.ControlSizeDefinitionProperty);
    }

    /// <summary>Asks every element above a descendant that needs to be measured to be measured as well, so that the next layout reaches the descendant.</summary>
    /// <param name="element">The root of the subtree.</param>
    /// <returns>True when the element or one of its descendants needs to be measured.</returns>
    internal static bool FixMeasureInvalidationPaths(DependencyObject element)
    {
        var measureInvalid = false;
        var childCount = VisualTreeHelper.GetChildrenCount(element);
        for (var index = 0; index < childCount; index++)
        {
            if (VisualTreeHelper.GetChild(element, index) is { } child)
            {
                measureInvalid |= FixMeasureInvalidationPaths(child);
            }
        }

        if (element is not UIElement uie)
        {
            return measureInvalid;
        }

        if (!uie.IsMeasureValid)
        {
            return true;
        }

        if (measureInvalid)
        {
            uie.InvalidateMeasure();
        }

        return measureInvalid;
    }

    /// <summary>Finds the popup an element is shown in, and makes it fade in and out unless the system uses high contrast.</summary>
    /// <param name="element">The element inside the popup.</param>
    /// <param name="popup">The popup, which is looked for only while it is null.</param>
    internal static void FindAndHookPopup(DependencyObject element, ref Popup popup)
    {
        if (popup is not null || TreeHelper.FindVisualRoot(element) is not { } rootVisual)
        {
            return;
        }

        popup = LogicalTreeHelper.GetParent(rootVisual) as Popup;
        if (popup is null)
        {
            return;
        }

        popup.Opened += OnPopupOpenedOrClosed;
        popup.Closed += OnPopupOpenedOrClosed;
        popup.PopupAnimation = PopupAnimation.None;
    }

    /// <summary>Gets the transform from the coordinates of a visual's presentation source to the pixels of its device.</summary>
    /// <param name="targetVisual">The visual.</param>
    /// <returns>The transform; the identity for a visual that is not presented.</returns>
    internal static Matrix GetTransformToDevice(Visual targetVisual) =>
        targetVisual is not null && PresentationSource.FromVisual(targetVisual)?.CompositionTarget is { } target ? target.TransformToDevice : Matrix.Identity;

    /// <summary>Lets an open popup fade, and a closed one or any popup under high contrast appear at once.</summary>
    /// <param name="sender">The popup.</param>
    /// <param name="e">The event data.</param>
    private static void OnPopupOpenedOrClosed(object sender, EventArgs e)
    {
        var popup = (Popup)sender;
        popup.PopupAnimation = SystemParameters.HighContrast || !popup.IsOpen ? PopupAnimation.None : PopupAnimation.Fade;
    }
}
