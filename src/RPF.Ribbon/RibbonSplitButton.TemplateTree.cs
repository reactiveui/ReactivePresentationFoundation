// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the trees of the default templates: the two parts and the popup of the drop down.</content>
public partial class RibbonSplitButton
{
    /// <summary>Builds the tree of the default template.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner) => CreateTemplateTree(owner, false);

    /// <summary>Builds the tree of a template.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="isCheckable">True when the header part is a toggle button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner, bool isCheckable)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);
        var outerBorder = TemplateTree.Named(names, OuterBorderName, new Border());
        outerBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        TemplateTree.Bind(outerBorder, Border.BackgroundProperty, owner, BackgroundProperty);
        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border());
        innerBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        innerBorder.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        var stackPanel = TemplateTree.Named(names, StackPanelName, new StackPanel());
        stackPanel.SetTemplateValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        _ = stackPanel.Children.Add(isCheckable ? CreateHeaderToggleButton(owner, names) : CreateHeaderButton(owner, names));
        _ = stackPanel.Children.Add(CreateToggleGrid(owner, names, isCheckable));
        innerBorder.Child = stackPanel;
        outerBorder.Child = innerBorder;
        _ = mainGrid.Children.Add(outerBorder);
        _ = mainGrid.Children.Add(CreatePopup(owner, names, mainGrid));
        return mainGrid;
    }

    /// <summary>Builds the tree of the template of a checkable button, whose header part is a toggle button.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateCheckableTemplateTree(Control owner) => CreateTemplateTree(owner, true);

    /// <summary>Builds the header part as a plain button, whose click is the click of the split button.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The header button.</returns>
    private static RibbonButton CreateHeaderButton(Control owner, NameScope names)
    {
        var button = TemplateTree.Named(names, HeaderButtonTemplatePartName, new RibbonButton());
        button.Resources.Add(TemplateTree.LargeImageMarginKey, LargeImageMargin);
        button.Focusable = false;
        button.Background = Brushes.Transparent;
        button.SetTemplateValue(RibbonControlService.ControlSizeDefinitionProperty, RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Large, false));
        button.QuickAccessToolBarControlSizeDefinition = RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Small, false);
        button.SetTemplateValue(RibbonControlService.CornerRadiusProperty, new CornerRadius(Corner, 0, 0, Corner));
        BindHeaderPart(button, owner);
        TemplateTree.Bind(button, RibbonButton.PressedBorderBrushProperty, owner, PressedBorderBrushProperty);
        TemplateTree.Bind(button, RibbonButton.PressedBackgroundProperty, owner, PressedBackgroundProperty);
        TemplateTree.Bind(button, RibbonButton.MouseOverBorderBrushProperty, owner, MouseOverBorderBrushProperty);
        TemplateTree.Bind(button, RibbonButton.MouseOverBackgroundProperty, owner, MouseOverBackgroundProperty);
        TemplateTree.Bind(button, RibbonButton.LabelProperty, owner, LabelProperty);
        TemplateTree.Bind(button, RibbonButton.LargeImageSourceProperty, owner, LargeImageSourceProperty);
        TemplateTree.Bind(button, RibbonButton.SmallImageSourceProperty, owner, SmallImageSourceProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipTitleProperty, owner, ToolTipTitleProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipDescriptionProperty, owner, ToolTipDescriptionProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipImageSourceProperty, owner, ToolTipImageSourceProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipFooterTitleProperty, owner, ToolTipFooterTitleProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipFooterDescriptionProperty, owner, ToolTipFooterDescriptionProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipFooterImageSourceProperty, owner, ToolTipFooterImageSourceProperty);
        TemplateTree.Bind(button, ButtonBase.CommandProperty, owner, CommandProperty);
        TemplateTree.Bind(button, ButtonBase.CommandParameterProperty, owner, CommandParameterProperty);
        TemplateTree.Bind(button, ButtonBase.CommandTargetProperty, owner, CommandTargetProperty);
        return button;
    }

    /// <summary>Builds the toggle button of the header part of a checkable split button, which checks the button.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The toggle button.</returns>
    private static RibbonToggleButton CreateHeaderToggleButton(Control owner, NameScope names)
    {
        var button = TemplateTree.Named(names, HeaderButtonTemplatePartName, new RibbonToggleButton());
        button.Resources.Add(TemplateTree.LargeImageMarginKey, LargeImageMargin);
        button.Focusable = false;
        button.Background = Brushes.Transparent;
        button.SetTemplateValue(RibbonControlService.ControlSizeDefinitionProperty, RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Large, false));
        button.QuickAccessToolBarControlSizeDefinition = RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Collapsed, false);
        button.SetTemplateValue(RibbonControlService.CornerRadiusProperty, new CornerRadius(Corner, 0, 0, Corner));
        BindHeaderPart(button, owner);
        TemplateTree.Bind(button, RibbonToggleButton.PressedBorderBrushProperty, owner, PressedBorderBrushProperty);
        TemplateTree.Bind(button, RibbonToggleButton.PressedBackgroundProperty, owner, PressedBackgroundProperty);
        TemplateTree.Bind(button, RibbonToggleButton.MouseOverBorderBrushProperty, owner, MouseOverBorderBrushProperty);
        TemplateTree.Bind(button, RibbonToggleButton.MouseOverBackgroundProperty, owner, MouseOverBackgroundProperty);
        TemplateTree.Bind(button, RibbonToggleButton.CheckedBorderBrushProperty, owner, CheckedBorderBrushProperty);
        TemplateTree.Bind(button, RibbonToggleButton.CheckedBackgroundProperty, owner, CheckedBackgroundProperty);
        TemplateTree.Bind(button, RibbonToggleButton.LabelProperty, owner, LabelProperty);
        TemplateTree.Bind(button, RibbonToggleButton.LargeImageSourceProperty, owner, LargeImageSourceProperty);
        TemplateTree.Bind(button, RibbonToggleButton.SmallImageSourceProperty, owner, SmallImageSourceProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipTitleProperty, owner, ToolTipTitleProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipDescriptionProperty, owner, ToolTipDescriptionProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipImageSourceProperty, owner, ToolTipImageSourceProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipFooterTitleProperty, owner, ToolTipFooterTitleProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipFooterDescriptionProperty, owner, ToolTipFooterDescriptionProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipFooterImageSourceProperty, owner, ToolTipFooterImageSourceProperty);
        TemplateTree.Bind(button, ButtonBase.CommandProperty, owner, CommandProperty);
        TemplateTree.Bind(button, ButtonBase.CommandParameterProperty, owner, CommandParameterProperty);
        TemplateTree.Bind(button, ButtonBase.CommandTargetProperty, owner, CommandTargetProperty);
        _ = button.SetTemplateBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(IsCheckedProperty), Mode = BindingMode.TwoWay });
        return button;
    }

    /// <summary>Gives the button of the header part what both kinds of buttons take from the split button.</summary>
    /// <param name="button">The button.</param>
    /// <param name="owner">The split button.</param>
    private static void BindHeaderPart(Control button, Control owner)
    {
        TemplateTree.Bind(button, BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(button, BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(button, HorizontalContentAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        TemplateTree.Bind(button, VerticalContentAlignmentProperty, owner, VerticalContentAlignmentProperty);
        TemplateTree.Bind(button, PaddingProperty, owner, PaddingProperty);
        TemplateTree.Bind(button, KeyTipService.KeyTipProperty, owner, HeaderKeyTipProperty);
        TemplateTree.Bind(button, RibbonControlService.QuickAccessToolBarIdProperty, owner, HeaderQuickAccessToolBarIdProperty);
        button.SetTemplateValue(RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty, true);
    }

    /// <summary>Builds the grid around the toggle button that opens the drop down, with the border that shows the highlight when the header button is disabled.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="isCheckable">True when the grid also holds the borders that draw the checked state in high contrast.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateToggleGrid(Control owner, NameScope names, bool isCheckable)
    {
        var grid = new Grid();
        var underlay = TemplateTree.Named(names, UnderlayBorderName, new Border());
        underlay.SetTemplateValue(OpacityProperty, UnderlayOpacity);
        underlay.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        _ = underlay.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty));
        _ = grid.Children.Add(underlay);
        _ = grid.Children.Add(CreateToggleButton(owner, names));
        if (!isCheckable)
        {
            return grid;
        }

        var bottom = TemplateTree.Named(names, OverlayBottomBorderName, new Border { Height = OverlayBottomHeight, VerticalAlignment = VerticalAlignment.Top });
        bottom.SetResourceReference(Border.BorderBrushProperty, SystemColors.HighlightBrushKey);
        var top = TemplateTree.Named(names, OverlayTopBorderName, new Border { Margin = new(1, 0, 1, 0) });
        top.SetResourceReference(Border.BorderBrushProperty, SystemColors.ControlLightBrushKey);
        _ = grid.Children.Add(bottom);
        _ = grid.Children.Add(top);
        return grid;
    }

    /// <summary>Builds the toggle button that opens the drop down, which takes the properties of the split button.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The toggle button.</returns>
    private static RibbonToggleButton CreateToggleButton(Control owner, NameScope names)
    {
        var toggle = TemplateTree.Named(names, ToggleButtonTemplatePartName, new RibbonToggleButton { ClickMode = ClickMode.Press });
        toggle.FocusVisualStyle = null;
        toggle.Background = Brushes.Transparent;
        toggle.SetTemplateValue(RibbonControlService.CornerRadiusProperty, new CornerRadius(0, Corner, Corner, 0));
        toggle.SetTemplateValue(RibbonControlService.ControlSizeDefinitionProperty, RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Collapsed, false));
        RibbonTwoLineText.SetPathData(toggle, ArrowGeometry);
        TemplateTree.Bind(toggle, RibbonToggleButton.LabelProperty, owner, LabelProperty);
        TemplateTree.Bind(toggle, BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.MouseOverBorderBrushProperty, owner, MouseOverBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.MouseOverBackgroundProperty, owner, MouseOverBackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.PressedBorderBrushProperty, owner, PressedBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.PressedBackgroundProperty, owner, PressedBackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.CheckedBorderBrushProperty, owner, CheckedBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.CheckedBackgroundProperty, owner, CheckedBackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.FocusedBorderBrushProperty, owner, FocusedBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.FocusedBackgroundProperty, owner, FocusedBackgroundProperty);
        TemplateTree.Bind(toggle, HorizontalContentAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        TemplateTree.Bind(toggle, VerticalContentAlignmentProperty, owner, VerticalContentAlignmentProperty);
        TemplateTree.Bind(toggle, PaddingProperty, owner, PaddingProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipTitleProperty, owner, DropDownToolTipTitleProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipDescriptionProperty, owner, DropDownToolTipDescriptionProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipImageSourceProperty, owner, DropDownToolTipImageSourceProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipFooterTitleProperty, owner, DropDownToolTipFooterTitleProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipFooterDescriptionProperty, owner, DropDownToolTipFooterDescriptionProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipFooterImageSourceProperty, owner, DropDownToolTipFooterImageSourceProperty);
        _ = toggle.SetTemplateBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(IsDropDownOpenProperty), Mode = BindingMode.TwoWay });
        return toggle;
    }

    /// <summary>Builds the popup of the drop down.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="placementTarget">The element the popup opens below.</param>
    /// <returns>The popup.</returns>
    private static Popup CreatePopup(Control owner, NameScope names, FrameworkElement placementTarget)
    {
        var popup = TemplateTree.Named(names, PopupTemplatePartName, new Popup
        {
            HorizontalOffset = 1,
            VerticalOffset = -1,
            AllowsTransparency = true,
            Placement = PlacementMode.Bottom,
            PlacementTarget = placementTarget,
            Focusable = false,
        });
        popup.SetTemplateResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        _ = popup.SetTemplateBinding(Popup.IsOpenProperty, TemplateTree.TemplatedParentBinding(IsDropDownOpenProperty));
        var shadow = TemplateTree.Named(names, ShadowName, new SystemDropShadowChrome());
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        KeyTipService.SetIsKeyTipScope(shadow, true);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        shadow.Child = CreateMenuBorder(owner, names);
        popup.Child = shadow;
        return popup;
    }

    /// <summary>Builds the borders of the popup around the items and the resize control.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The outer border.</returns>
    private static Border CreateMenuBorder(Control owner, NameScope names)
    {
        var menuBorder = TemplateTree.Named(names, MenuBorderName, new Border());
        menuBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        _ = menuBorder.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        _ = menuBorder.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BackgroundProperty));
        TemplateTree.Bind(menuBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        var innerBorder = TemplateTree.Named(names, SubMenuInnerBorderName, new Border { BorderThickness = default });
        innerBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        innerBorder.SetTemplateValue(Border.BackgroundProperty, PopupHighlight);
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _ = grid.Children.Add(CreateScrollViewer(names, menuBorder, innerBorder));
        _ = grid.Children.Add(CreateResizeControl(names));
        innerBorder.Child = grid;
        menuBorder.Child = innerBorder;
        return menuBorder;
    }

    /// <summary>Builds the scroll viewer around the items, with the canvas that keeps the background in place.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="menuBorder">The outer border of the popup.</param>
    /// <param name="innerBorder">The inner border of the popup.</param>
    /// <returns>The scroll viewer.</returns>
    private static ScrollViewer CreateScrollViewer(NameScope names, Border menuBorder, Border innerBorder)
    {
        var scrollViewer = TemplateTree.Named(names, SubMenuScrollViewerTemplatePartName, new ScrollViewer { Margin = new(1) });
        Grid.SetRow(scrollViewer, 1);
        scrollViewer.SetTemplateResourceReference(StyleProperty, MenuScrollViewerKey);
        var presenter = TemplateTree.Named(names, ItemsPresenterTemplatePartName, new ItemsPresenter());
        KeyboardNavigation.SetTabNavigation(presenter, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(presenter, KeyboardNavigationMode.Cycle);
        Grid.SetIsSharedSizeScope(presenter, true);
        var content = new Grid();
        RenderOptions.SetClearTypeHint(content, ClearTypeHint.Enabled);
        _ = content.Children.Add(CreateBackgroundCanvas(names, menuBorder, innerBorder));
        _ = content.Children.Add(presenter);
        scrollViewer.Content = content;
        return scrollViewer;
    }

    /// <summary>Builds the canvas that repeats the borders of the popup behind the items, so the background does not scroll with them.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="menuBorder">The outer border of the popup.</param>
    /// <param name="innerBorder">The inner border of the popup.</param>
    /// <returns>The canvas.</returns>
    private static Canvas CreateBackgroundCanvas(NameScope names, Border menuBorder, Border innerBorder)
    {
        var canvas = TemplateTree.Named(names, BackgroundCanvasName, new Canvas
        {
            Height = 0,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        });
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OpaqueRectName, menuBorder));
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OverlayRectName, innerBorder));
        return canvas;
    }

    /// <summary>Builds a rectangle with the size and the background of a border.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="name">The name of the rectangle.</param>
    /// <param name="border">The border.</param>
    /// <returns>The rectangle.</returns>
    private static Rectangle CreateBackgroundRectangle(NameScope names, string name, Border border)
    {
        var rectangle = TemplateTree.Named(names, name, new Rectangle { RadiusX = Corner, RadiusY = Corner });
        TemplateTree.Bind(rectangle, HeightProperty, border, ActualHeightProperty);
        TemplateTree.Bind(rectangle, WidthProperty, border, ActualWidthProperty);
        TemplateTree.Bind(rectangle, Shape.FillProperty, border, Border.BackgroundProperty);
        return rectangle;
    }

    /// <summary>Builds the border with the thumb that resizes the drop down, which is shown for a gallery that can be resized.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateResizeControl(NameScope names)
    {
        var control = TemplateTree.Named(names, ResizeControlName, new Border());
        control.SetTemplateValue(Grid.RowProperty, ResizeRow);
        control.SetTemplateValue(Border.BorderThicknessProperty, new Thickness(0, 1, 0, 0));
        control.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        control.SetTemplateValue(Border.BackgroundProperty, RibbonResizeThumbStyles.BarBackground);
        _ = control.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        var thumb = TemplateTree.Named(names, ResizeThumbTemplatePartName, new Thumb());
        thumb.SetTemplateResourceReference(StyleProperty, RibbonResizeThumbStyles.BottomRightKey);
        control.Child = thumb;
        return control;
    }
}
