// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the triggers of the default templates for high contrast.</content>
public partial class RibbonSplitButton
{
    /// <summary>Adds the triggers for high contrast, which replace the colors of the ribbon with the colors of the system.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="isCheckable">True for the template of a checkable button.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers, bool isCheckable)
    {
        triggers.Add(CreateHighContrastBaseTrigger(isCheckable));
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();
        var isChecked = (TemplateTree.SelfBinding(IsCheckedProperty), true);
        var headerEnabled = (CreateElementBinding(HeaderButtonTemplatePartName, IsEnabledProperty), true);
        if (isCheckable)
        {
            triggers.Add(CreateCheckedTrigger(isChecked, highContrast, true));
        }

        var highlight = new DynamicResourceExtension(SystemColors.HighlightBrushKey);
        var mouseOver = (TemplateTree.SelfBinding(IsMouseOverProperty), true);
        var hoverSetters = new List<Setter> { new(Border.BackgroundProperty, highlight, OuterBorderName) };
        if (isCheckable)
        {
            hoverSetters.Add(new(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName));
        }

        triggers.Add(TemplateTree.CreateMultiDataTrigger([mouseOver, headerEnabled, (highContrast, true)], [.. hoverSetters]));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [mouseOver, (CreateElementBinding(HeaderButtonTemplatePartName, IsEnabledProperty), false), (highContrast, true)],
            new Setter(OpacityProperty, 1.0, UnderlayBorderName),
            new Setter(Border.BackgroundProperty, highlight, UnderlayBorderName)));
        var toggleFocused = (CreateElementBinding(ToggleButtonTemplatePartName, IsKeyboardFocusedProperty), true);
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [toggleFocused, (highContrast, true)],
            new Setter(Border.BackgroundProperty, highlight, OuterBorderName),
            new Setter(BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), HeaderButtonTemplatePartName)));
        if (!isCheckable)
        {
            triggers.Add(CreateCheckedTrigger(isChecked, highContrast, false));
        }

        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [mouseOver, isChecked, (highContrast, true)],
            new Setter(BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), ToggleButtonTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [toggleFocused, isChecked, (highContrast, true)],
            new Setter(BorderBrushProperty, highlight, HeaderButtonTemplatePartName),
            new Setter(BorderBrushProperty, highlight, ToggleButtonTemplatePartName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsInQuickAccessToolBarProperty,
            true,
            new Setter(RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty, false, HeaderButtonTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainGridName)));
    }

    /// <summary>Creates the trigger for high contrast that replaces the colors of both parts and of the popup.</summary>
    /// <param name="isCheckable">True for the template of a checkable button, whose inner border keeps its corners.</param>
    /// <returns>The trigger.</returns>
    private static DataTrigger CreateHighContrastBaseTrigger(bool isCheckable)
    {
        var trigger = TemplateTree.CreateHighContrastTrigger(
            new Setter(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), MenuBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), MenuBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName));
        if (!isCheckable)
        {
            trigger.Setters.Add(new Setter(Border.CornerRadiusProperty, default(CornerRadius), InnerBorderName));
            trigger.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName));
        }

        trigger.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Transparent, SubMenuInnerBorderName));
        trigger.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), ResizeControlName));
        trigger.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), ResizeControlName));
        trigger.Setters.Add(new Setter(RibbonControlService.CornerRadiusProperty, default(CornerRadius), HeaderButtonTemplatePartName));
        trigger.Setters.Add(new Setter(RibbonControlService.CornerRadiusProperty, default(CornerRadius), ToggleButtonTemplatePartName));
        trigger.Setters.Add(new Setter(OpacityProperty, 0.0, UnderlayBorderName));
        return trigger;
    }

    /// <summary>Creates the trigger for high contrast while the button is checked.</summary>
    /// <param name="isChecked">The condition that the button is checked.</param>
    /// <param name="highContrast">The binding to the high contrast setting.</param>
    /// <param name="isCheckable">True for the template of a checkable button, which draws the checked state with two borders over the toggle button.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateCheckedTrigger((Binding Binding, bool Value) isChecked, Binding highContrast, bool isCheckable)
    {
        var trigger = TemplateTree.CreateMultiDataTrigger(
            [isChecked, (highContrast, true)],
            new Setter(BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), ToggleButtonTemplatePartName));
        if (isCheckable)
        {
            trigger.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(1), OverlayBottomBorderName));
            trigger.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(0, 1, 0, 0), OverlayTopBorderName));
            return trigger;
        }

        trigger.Setters.Insert(0, new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName));
        return trigger;
    }

    /// <summary>Creates a binding to a property of a part of the template.</summary>
    /// <param name="elementName">The name of the part.</param>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateElementBinding(string elementName, DependencyProperty property) => new() { ElementName = elementName, Path = new(property) };
}
