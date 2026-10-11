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

/// <content>Builds the trees of the two default templates: the image, the label, the box and the popup of the drop down.</content>
public partial class RibbonComboBox
{
    /// <summary>Builds the tree of a template: the image, the label and the box in a border, with the popup of the drop down.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="editable">True for the template of an editable combo box, whose box is a text box.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner, bool editable)
    {
        var mainBorder = new Border();
        var names = TemplateTree.CreateNames(mainBorder);
        _ = TemplateTree.Named(names, MainBorderName, mainBorder);
        var outer = new Grid { Margin = OuterGridMargin, SnapsToDevicePixels = true };
        outer.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        outer.ColumnDefinitions.Add(CreateColumn(owner));
        outer.RowDefinitions.Add(new() { Height = GridLength.Auto });
        outer.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var box = CreateBoxBorder(owner, names);
        _ = outer.Children.Add(CreateImage(owner, names));
        _ = outer.Children.Add(CreateContent(owner, names, box, editable));
        _ = outer.Children.Add(CreatePopup(owner, names, box));
        mainBorder.Child = outer;
        return mainBorder;
    }

    /// <summary>Creates a column whose width is automatic, or a star while the size definition of the combo box has a star width.</summary>
    /// <param name="owner">The combo box.</param>
    /// <returns>The column.</returns>
    private static ColumnDefinition CreateColumn(Control owner)
    {
        var column = new ColumnDefinition { Width = GridLength.Auto };
        var binding = TemplateTree.OwnerBinding(owner, ControlSizeDefinitionProperty, RibbonControlSizeDefinition.WidthProperty);
        binding.Converter = StarColumnConverter.Instance;
        _ = BindingOperations.SetBinding(column, ColumnDefinition.WidthProperty, binding);
        return column;
    }

    /// <summary>Builds the image of the template, which shows the large image above the label.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The image.</returns>
    private static Image CreateImage(Control owner, NameScope names)
    {
        var image = TemplateTree.Named(names, ImageName, new Image { VerticalAlignment = VerticalAlignment.Center });
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        image.SetTemplateValue(Grid.RowProperty, 0);
        image.SetTemplateValue(Grid.ColumnProperty, ContentColumn);
        image.SetTemplateValue(MarginProperty, UnitMargin);
        image.SetTemplateValue(WidthProperty, LargeImageSize);
        image.SetTemplateValue(HeightProperty, LargeImageSize);
        TemplateTree.Bind(image, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        TemplateTree.Bind(image, Image.SourceProperty, owner, LargeImageSourceProperty);
        return image;
    }

    /// <summary>Builds the border around the box, which the popup opens below.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateBoxBorder(Control owner, NameScope names)
    {
        var border = TemplateTree.Named(names, BoxBorderName, new Border { Height = BoxHeight });
        Grid.SetColumn(border, ContentColumn);
        Grid.SetColumnSpan(border, BorderColumnSpan);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(border, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        return border;
    }

    /// <summary>Builds the grid that holds the label and the box.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="box">The border around the box.</param>
    /// <param name="editable">True for the template of an editable combo box.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateContent(Control owner, NameScope names, Border box, bool editable)
    {
        var grid = TemplateTree.Named(names, GridName, new Grid { VerticalAlignment = VerticalAlignment.Top, Margin = UnitMargin });
        grid.SetTemplateValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        Grid.SetRow(grid, ContentRow);
        Grid.SetColumn(grid, ContentColumn);
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(CreateColumn(owner));
        _ = grid.Children.Add(CreateLabel(owner, names));
        _ = grid.Children.Add(box);
        _ = grid.Children.Add(editable ? CreateEditableBox(owner, names) : CreateSelectionBox(owner, names));
        return grid;
    }

    /// <summary>Builds the label of the template with the rectangle that shows the keyboard focus.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid with the label.</returns>
    private static Grid CreateLabel(Control owner, NameScope names)
    {
        var panel = TemplateTree.Named(names, TwoLineTextPanelName, new Grid { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center });
        var label = TemplateTree.Named(names, TwoLineTextName, new RibbonTwoLineText
        {
            TextAlignment = TextAlignment.Center,
            LineHeight = LabelLineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        });
        label.SetTemplateValue(MarginProperty, HorizontalMargin);
        TemplateTree.Bind(label, RibbonTwoLineText.TextProperty, owner, LabelProperty);
        _ = panel.Children.Add(label);
        var focusVisual = TemplateTree.Named(names, FocusVisualName, new Rectangle
        {
            Margin = UnitMargin,
            StrokeThickness = 1,
            StrokeDashArray = [DashLength, DashGap],
        });
        focusVisual.SetTemplateValue(Shape.StrokeProperty, Brushes.Black);
        focusVisual.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        _ = panel.Children.Add(focusVisual);
        Grid.SetColumn(panel, 0);
        return panel;
    }

    /// <summary>Builds the box of a combo box that is not editable: the selection, and the toggle button that covers it.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateSelectionBox(Control owner, NameScope names)
    {
        var grid = new Grid { Height = BoxHeight };
        Grid.SetColumn(grid, ContentColumn);
        Grid.SetIsSharedSizeScope(grid, true);
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto, SharedSizeGroup = ToggleButtonGroup });
        var selection = new Grid { IsHitTestVisible = false };
        TemplateTree.Bind(selection, MarginProperty, owner, PaddingProperty);
        TemplateTree.Bind(selection, WidthProperty, owner, SelectionBoxWidthProperty);
        TemplateTree.Bind(selection, VerticalAlignmentProperty, owner, VerticalContentAlignmentProperty);
        TemplateTree.Bind(selection, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        TemplateTree.Bind(selection, SnapsToDevicePixelsProperty, owner, SnapsToDevicePixelsProperty);
        var presenter = TemplateTree.Named(names, ContentHostName, new ContentPresenter { Margin = HorizontalMargin });
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, SelectionBoxItemProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, SelectionBoxItemTemplateProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateSelectorProperty, owner, SelectionBoxItemTemplateSelectorProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentStringFormatProperty, owner, SelectionBoxItemStringFormatProperty);
        _ = selection.Children.Add(presenter);
        _ = grid.Children.Add(selection);
        var toggle = CreateToggleButton(owner, names, ToggleButtonStyleKey);
        Grid.SetColumnSpan(toggle, BorderColumnSpan);
        _ = grid.Children.Add(toggle);
        return grid;
    }

    /// <summary>Builds the box of an editable combo box: the text box, and the toggle button beside it.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateEditableBox(Control owner, NameScope names)
    {
        var grid = new Grid { Height = BoxHeight };
        Grid.SetColumn(grid, ContentColumn);
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        var textBox = TemplateTree.Named(names, EditableTextBoxTemplateName, new TextBox());
        TemplateTree.Bind(textBox, WidthProperty, owner, SelectionBoxWidthProperty);
        TemplateTree.Bind(textBox, MarginProperty, owner, PaddingProperty);
        textBox.SetTemplateResourceReference(StyleProperty, EditableTextBoxStyleKey);
        _ = textBox.SetTemplateBinding(TextBoxBase.IsReadOnlyProperty, TemplateTree.TemplatedParentBinding(IsReadOnlyProperty));
        _ = grid.Children.Add(textBox);
        var toggle = CreateToggleButton(owner, names, EditableToggleButtonStyleKey);
        Grid.SetColumn(toggle, 1);
        toggle.IsTabStop = false;
        _ = grid.Children.Add(toggle);
        return grid;
    }

    /// <summary>Builds the toggle button that opens the drop down, whose style draws the arrow.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="styleKey">The key of the style of the toggle button.</param>
    /// <returns>The toggle button.</returns>
    private static RibbonToggleButton CreateToggleButton(Control owner, NameScope names, ComponentResourceKey styleKey)
    {
        var toggle = TemplateTree.Named(names, ToggleButtonTemplatePartName, new RibbonToggleButton());
        toggle.SetTemplateValue(BackgroundProperty, Brushes.Transparent);
        toggle.SetTemplateValue(BorderBrushProperty, Brushes.Transparent);
        toggle.SetTemplateResourceReference(StyleProperty, styleKey);
        TemplateTree.Bind(toggle, BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.CheckedBorderBrushProperty, owner, PressedBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.CheckedBackgroundProperty, owner, PressedBackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.PressedBackgroundProperty, owner, PressedBackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.PressedBorderBrushProperty, owner, PressedBorderBrushProperty);
        _ = toggle.SetTemplateBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(IsDropDownOpenProperty), Mode = BindingMode.TwoWay });
        return toggle;
    }

    /// <summary>Builds the popup of the drop down.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="box">The border around the box, which the popup opens below and whose width is the smallest width of the popup.</param>
    /// <returns>The popup.</returns>
    private static Popup CreatePopup(Control owner, NameScope names, Border box)
    {
        var popup = TemplateTree.Named(names, PopupPartName, new Popup
        {
            HorizontalOffset = PopupHorizontalOffset,
            VerticalOffset = PopupVerticalOffset,
            AllowsTransparency = true,
            Placement = PlacementMode.Bottom,
            PlacementTarget = box,
            Focusable = false,
        });
        popup.SetTemplateResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        _ = popup.SetTemplateBinding(Popup.IsOpenProperty, TemplateTree.TemplatedParentBinding(IsDropDownOpenProperty));
        var shadow = TemplateTree.Named(names, ShadowName, new SystemDropShadowChrome());
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        TemplateTree.Bind(shadow, MinWidthProperty, box, ActualWidthProperty);
        KeyTipService.SetIsKeyTipScope(shadow, true);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        shadow.Child = CreateMenuBorder(owner, names);
        popup.Child = shadow;
        return popup;
    }

    /// <summary>Builds the borders of the popup around the items and the resize control.</summary>
    /// <param name="owner">The combo box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The outer border.</returns>
    private static Border CreateMenuBorder(Control owner, NameScope names)
    {
        var menuBorder = TemplateTree.Named(names, MenuBorderName, new Border { CornerRadius = new(Corner) });
        _ = menuBorder.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        _ = menuBorder.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BackgroundProperty));
        TemplateTree.Bind(menuBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        var innerBorder = TemplateTree.Named(names, SubMenuInnerBorderName, new Border { CornerRadius = new(Corner) });
        innerBorder.SetTemplateValue(Border.BackgroundProperty, PopupHighlight);
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var presenter = TemplateTree.Named(names, ItemsPresenterPartName, new ItemsPresenter { Margin = UnitMargin });
        Grid.SetRow(presenter, 1);
        Grid.SetIsSharedSizeScope(presenter, true);
        KeyboardNavigation.SetTabNavigation(presenter, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(presenter, KeyboardNavigationMode.Cycle);
        TemplateTree.Bind(presenter, SnapsToDevicePixelsProperty, owner, SnapsToDevicePixelsProperty);
        _ = grid.Children.Add(presenter);
        _ = grid.Children.Add(CreateResizeControl(names));
        innerBorder.Child = grid;
        menuBorder.Child = innerBorder;
        return menuBorder;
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
        var thumb = TemplateTree.Named(names, ResizeThumbPartName, new Thumb());
        thumb.SetTemplateResourceReference(StyleProperty, RibbonResizeThumbStyles.BottomRightKey);
        control.Child = thumb;
        return control;
    }
}
