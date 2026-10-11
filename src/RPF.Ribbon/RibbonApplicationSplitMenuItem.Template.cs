// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using static System.Windows.Controls.Ribbon.RibbonApplicationMenuParts;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the item, which WPF reads from its theme dictionary: one template for each level, and one for each of them for a checkable item.</content>
public partial class RibbonApplicationSplitMenuItem
{
    /// <summary>The name of the grid that holds the whole item, which sets the foreground of its text.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border behind the header button, which shows the highlight of the left part.</summary>
    private const string HighlightLeftBorderName = "HighlightLeftBorder";

    /// <summary>The name of the border behind the arrow button, which shows the highlight of the right part.</summary>
    private const string HighlightRightBorderName = "HighlightRightBorder";

    /// <summary>The name of the border that overlays the highlight of the left part.</summary>
    private const string HighlightLeftBorderOverlayName = "HighlightLeftBorderOverlay";

    /// <summary>The name of the border that overlays the highlight of the right part.</summary>
    private const string HighlightRightBorderOverlayName = "HighlightRightBorderOverlay";

    /// <summary>The name of the template part that is the button of the header.</summary>
    private const string HeaderButtonPartName = "PART_HeaderButton";

    /// <summary>The name of the template part that is the toggle button that opens the submenu.</summary>
    private const string ArrowButtonPartName = "PART_ArrowToggleButton";

    /// <summary>The brush that lightens the part of the item the mouse is not over.</summary>
    private static readonly Brush PartOverlay = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));

    /// <summary>The padding of the header.</summary>
    private static readonly Thickness ItemPadding = new(3, 2, 3, 2);

    /// <summary>Creates the default style: a transparent item whose templates take the colors of the ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonApplicationSplitMenuItem));
        RibbonResizeThumbStyles.AddTo(style.Resources);
        AddPartStyles(style.Resources);
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, CreateItemsControlBinding(HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, CreateItemsControlBinding(VerticalContentAlignmentProperty)));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(PaddingProperty, ItemPadding));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(CheckedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.CheckedBorderBrushProperty)));
        style.Setters.Add(new Setter(CheckedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.CheckedBackgroundProperty)));

        // The focused brushes are used when the control is added to the quick access tool bar.
        style.Setters.Add(new Setter(RibbonControlService.FocusedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.FocusedBorderBrushProperty)));
        style.Setters.Add(new Setter(RibbonControlService.FocusedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.FocusedBackgroundProperty)));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(ToolTipService.IsEnabledProperty, false));
        style.Setters.Add(new Setter(TemplateProperty, CreateTemplate(RibbonApplicationMenuItemLevel.Top, false)));
        AddLevelTrigger(style, RibbonApplicationMenuItemLevel.Top, true);
        AddLevelTrigger(style, RibbonApplicationMenuItemLevel.Middle, false);
        AddLevelTrigger(style, RibbonApplicationMenuItemLevel.Middle, true);
        AddLevelTrigger(style, RibbonApplicationMenuItemLevel.Sub, false);
        AddLevelTrigger(style, RibbonApplicationMenuItemLevel.Sub, true);
        return style;
    }

    /// <summary>Adds the trigger that gives the item the template of a level while it is or is not checkable.</summary>
    /// <param name="style">The style.</param>
    /// <param name="level">The level.</param>
    /// <param name="isCheckable">True for the template of a checkable item.</param>
    private static void AddLevelTrigger(Style style, RibbonApplicationMenuItemLevel level, bool isCheckable) =>
        style.Triggers.Add(TemplateTree.CreateMultiTrigger(
            [(LevelProperty, level), (IsCheckableProperty, isCheckable)],
            new Setter(TemplateProperty, CreateTemplate(level, isCheckable))));

    /// <summary>Creates the template of a level with its triggers for scrolling, galleries, resizing, states and high contrast.</summary>
    /// <param name="level">The level.</param>
    /// <param name="isCheckable">True when the header button is a toggle button.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(RibbonApplicationMenuItemLevel level, bool isCheckable)
    {
        var isTop = level == RibbonApplicationMenuItemLevel.Top;
        var template = new ControlTemplate(typeof(RibbonApplicationSplitMenuItem)) { Factory = owner => CreateTemplateTree(owner, level, isCheckable) };
        AddDropDownTriggers(template.Triggers, !isTop, !isTop);
        AddStateTriggers(template.Triggers);
        AddHighlightTriggers(template.Triggers);
        AddPressedAndDisabledTriggers(template.Triggers);
        AddHighContrastTriggers(template.Triggers, isTop);
        return template;
    }

    /// <summary>Adds the triggers for the check mark, the image, the arrow button and the popup.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddStateTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            IsCheckedProperty,
            true,
            new Setter(VisibilityProperty, Visibility.Visible, CheckMarkName),
            new Setter(VisibilityProperty, Visibility.Visible, CheckMarkBorderName),
            new Setter(VisibilityProperty, Visibility.Hidden, ImageName)));
        triggers.Add(TemplateTree.CreateTrigger(ImageSourceProperty, null, new Setter(VisibilityProperty, Visibility.Collapsed, ImageName)));
        triggers.Add(TemplateTree.CreateTrigger(HasItemsProperty, true, new Setter(VisibilityProperty, Visibility.Visible, ArrowButtonPartName)));
        triggers.Add(TemplateTree.CreateTrigger(
            HeaderQuickAccessToolBarIdProperty,
            null,
            new Setter(RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty, false, HeaderButtonPartName)));
        AddPopupTriggers(triggers);
    }

    /// <summary>Adds the triggers that highlight the parts of the item the mouse or the focus is on.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighlightTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            IsHighlightedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), HighlightLeftBorderName),
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), HighlightLeftBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), ArrowButtonPartName)));
        triggers.Add(CreateMultiSourceTrigger(
            [(null, IsHighlightedProperty, true), (ArrowButtonPartName, VisibilityProperty, Visibility.Visible)],
            new Setter(Border.BackgroundProperty, PartOverlay, HighlightRightBorderOverlayName)));
        triggers.Add(TemplateTree.CreateTrigger(IsSubmenuOpenProperty, true, new Setter(Border.BackgroundProperty, Brushes.Transparent, HighlightRightBorderOverlayName)));
        triggers.Add(CreateMultiSourceTrigger(
            [(null, IsHighlightedProperty, true), (HeaderButtonPartName, IsMouseOverProperty, false), (ArrowButtonPartName, VisibilityProperty, Visibility.Visible)],
            new Setter(Border.BackgroundProperty, PartOverlay, HighlightLeftBorderOverlayName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsCheckedProperty,
            true,
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(CheckedBorderBrushProperty), ArrowButtonPartName)));
    }

    /// <summary>Adds the triggers for a pressed and a disabled item and for a disabled header button.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddPressedAndDisabledTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            IsPressedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(PressedBackgroundProperty), HighlightLeftBorderName),
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(PressedBackgroundProperty), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(PressedBorderBrushProperty), HighlightLeftBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(PressedBorderBrushProperty), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(PressedBorderBrushProperty), ArrowButtonPartName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledOpacity, ArrowButtonPartName),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, ArrowButtonPartName)));
        var headerDisabled = new Trigger { SourceName = HeaderButtonPartName, Property = IsEnabledProperty, Value = false };
        headerDisabled.Setters.Add(new Setter(OpacityProperty, DisabledOpacity, ImageName));
        headerDisabled.Setters.Add(new Setter(OpacityProperty, DisabledOpacity, CheckMarkBorderName));
        headerDisabled.Setters.Add(new Setter(TextElement.ForegroundProperty, DisabledForeground, HeaderButtonPartName));
        triggers.Add(headerDisabled);
    }

    /// <summary>Adds the triggers for high contrast, which replace the colors of the ribbon with the colors of the system.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="isTop">True for the template of the first level, whose popup has two borders.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers, bool isTop)
    {
        var setters = new List<Setter>
        {
            new(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainGridName),
            new(Border.CornerRadiusProperty, default(CornerRadius), HighlightLeftBorderName),
            new(Border.CornerRadiusProperty, default(CornerRadius), HighlightRightBorderName),
            new(Border.BorderBrushProperty, Brushes.Transparent, HighlightLeftBorderName),
            new(Border.BorderBrushProperty, Brushes.Transparent, HighlightRightBorderName),
            new(Border.BackgroundProperty, Brushes.Transparent, HighlightLeftBorderName),
            new(Border.BackgroundProperty, Brushes.Transparent, HighlightRightBorderName),
            new(Border.BackgroundProperty, Brushes.Transparent, HighlightLeftBorderOverlayName),
            new(Border.BackgroundProperty, Brushes.Transparent, HighlightRightBorderOverlayName),
            new(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName),
            new(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
        };
        if (isTop)
        {
            setters.Add(new(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), PopupBorderName));
            setters.Add(new(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), PopupBorderName));
            setters.Add(new(Border.BackgroundProperty, Brushes.Transparent, PopupOverlayBorderName));
            setters.Add(new(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), PopupOverlayBorderName));
        }
        else
        {
            setters.Add(new(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), MenuBorderName));
            setters.Add(new(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), MenuBorderName));
        }

        setters.Add(new(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), ResizeControlName));
        setters.Add(new(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), ResizeControlName));
        setters.Add(new(Shape.FillProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), CheckMarkName));
        setters.Add(new(Shapes.Path.DataProperty, HighContrastCheckMarkGeometry, CheckMarkName));
        setters.Add(new(Border.CornerRadiusProperty, default(CornerRadius), CheckMarkBorderName));
        setters.Add(new(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), CheckMarkBorderName));
        setters.Add(new(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowFrameBrushKey), CheckMarkBorderName));
        triggers.Add(TemplateTree.CreateHighContrastTrigger([.. setters]));
        AddHighContrastStateTriggers(triggers);
    }

    /// <summary>Adds the triggers for high contrast and a highlighted, a checked or a disabled item.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighContrastStateTriggers(TriggerCollection triggers)
    {
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsHighlightedProperty), true), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ArrowButtonPartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ArrowButtonPartName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), HighlightLeftBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), HighlightLeftBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), HighlightRightBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsCheckedProperty), true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ArrowButtonPartName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainGridName),
            new Setter(OpacityProperty, 1.0, CheckMarkBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), CheckMarkBorderName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), CheckMarkName)));
    }

    /// <summary>Creates a trigger that is active while every one of its conditions holds, each on the item or on a part of the template.</summary>
    /// <param name="conditions">The names of the parts, which are null for the item, the properties and the values.</param>
    /// <param name="setters">The setters of the trigger.</param>
    /// <returns>The trigger.</returns>
    private static MultiTrigger CreateMultiSourceTrigger((string SourceName, DependencyProperty Property, object Value)[] conditions, params Setter[] setters)
    {
        var trigger = new MultiTrigger();
        foreach (var (sourceName, property, value) in conditions)
        {
            trigger.Conditions.Add(sourceName is null ? new(property, value) : new Condition(property, value, sourceName));
        }

        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        return trigger;
    }

    /// <summary>Creates a binding to a property of the nearest items control above the item.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateItemsControlBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(ItemsControl), 1), Path = new(property) };
}
