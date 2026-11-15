// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the button, which WPF reads from its theme dictionary: a toggle button that shows the current filter, and a popup.</content>
public partial class RibbonFilterMenuButton
{
    /// <summary>The name of the border that draws the background of the toggle button.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the label that draws the arrow of the toggle button.</summary>
    private const string TwoLineTextName = "TwoLineText";

    /// <summary>The name of the chrome that draws the shadow of the popup.</summary>
    private const string ShadowName = "Shadow";

    /// <summary>The name of the border around the popup.</summary>
    private const string MenuBorderName = "MenuBorder";

    /// <summary>The name of the border that lightens the popup.</summary>
    private const string SubMenuInnerBorderName = "SubMenuInnerBorder";

    /// <summary>The name of the canvas that keeps the background in place behind scrolled items.</summary>
    private const string BackgroundCanvasName = "BackgroundCanvas";

    /// <summary>The name of the rectangle that repeats the outer border behind the items.</summary>
    private const string OpaqueRectName = "OpaqueRect";

    /// <summary>The name of the rectangle that repeats the inner border behind the items.</summary>
    private const string OverlayRectName = "OverlayRect";

    /// <summary>The name of the template part that is the popup of the drop down.</summary>
    private const string PopupTemplatePartName = "PART_Popup";

    /// <summary>The name of the template part that is the scroll viewer around the items.</summary>
    private const string SubMenuScrollViewerTemplatePartName = "PART_SubMenuScrollViewer";

    /// <summary>The name of the template part that is the presenter of the items.</summary>
    private const string ItemsPresenterTemplatePartName = "ItemsPresenter";

    /// <summary>The data of the geometry of the arrow of the toggle button.</summary>
    private const string ArrowData = "M 0 0 L 2.5 3 L 5 0 Z";

    /// <summary>The radius of the corners.</summary>
    private const double Corner = 2;

    /// <summary>The radius of the upper corners of the toggle button.</summary>
    private const double TopCorner = 2;

    /// <summary>The space the shadow takes on the right and below the popup.</summary>
    private const double ShadowSize = 5;

    /// <summary>The height of a line of the label of the toggle button.</summary>
    private const double LabelLineHeight = 13;

    /// <summary>The geometry of the arrow of the toggle button.</summary>
    private static readonly Geometry ArrowGeometry = CreateGeometry(ArrowData);

    /// <summary>The key of the template of the toggle button, which the style has in its resources.</summary>
    private static readonly ComponentResourceKey ToggleButtonTemplateKey = new(typeof(RibbonFilterMenuButton), "ToggleButtonTemplate");

    /// <summary>The key of the style a menu gives the scroll viewer around its items.</summary>
    private static readonly ComponentResourceKey MenuScrollViewerKey = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>The brush of the button when the mouse is not over it.</summary>
    private static readonly Brush ButtonBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x95, 0x95, 0x95));

    /// <summary>The foreground of the button while the mouse is over it or the focus is in it.</summary>
    private static readonly Brush ActiveForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0xFF, 0xD2, 0x32));

    /// <summary>The brush that lightens the popup.</summary>
    private static readonly Brush PopupHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF));

    /// <summary>The color of the shadow of the popup.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The padding of the button.</summary>
    private static readonly Thickness ButtonPadding = new(6, 0, 0, 0);

    /// <summary>The template of the menu item that shows the current filter: the header on the background of the item.</summary>
    private static readonly ControlTemplate CurrentFilterItemTemplate = CreateCurrentFilterItemTemplate();

    /// <summary>Creates the default style: white on gray, which turns yellow while the mouse is over the button or the focus is in it.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonFilterMenuButton));
        style.Resources.Add(ToggleButtonTemplateKey, CreateToggleButtonTemplate());
        style.Setters.Add(new Setter(ForegroundProperty, Brushes.White));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(BackgroundProperty, ButtonBackground));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, null));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, null));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(PaddingProperty, ButtonPadding));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        AddStateTriggers(style.Triggers);
        return style;
    }

    /// <summary>Creates the default template with the triggers for scrolling, the shadow and high contrast.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonFilterMenuButton)) { Factory = CreateTemplateTree };

        // The background stays in place while the items are scrolled by pixels.
        var scrolling = new Trigger { SourceName = SubMenuScrollViewerTemplatePartName, Property = ScrollViewer.CanContentScrollProperty, Value = false };
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), OverlayRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), OverlayRectName));
        template.Triggers.Add(scrolling);
        var shadow = new Trigger { SourceName = PopupTemplatePartName, Property = Popup.HasDropShadowProperty, Value = true };
        shadow.Setters.Add(new Setter(MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName));
        template.Triggers.Add(shadow);
        var closed = new Trigger { SourceName = PopupTemplatePartName, Property = Popup.IsOpenProperty, Value = false };
        closed.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName));
        template.Triggers.Add(closed);
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new Setter(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
            new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), SubMenuScrollViewerTemplatePartName),
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), MenuBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), MenuBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SubMenuInnerBorderName)));
        return template;
    }

    /// <summary>Adds the triggers of the style for high contrast, the mouse and the focus.</summary>
    /// <param name="triggers">The triggers of the style.</param>
    private static void AddStateTriggers(TriggerCollection triggers)
    {
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();
        var open = TemplateTree.SelfBinding(IsDropDownOpenProperty);
        var mouseOver = TemplateTree.SelfBinding(IsMouseOverProperty);
        var focused = TemplateTree.SelfBinding(IsKeyboardFocusWithinProperty);
        triggers.Add(TemplateTree.CreateDataTrigger(
            highContrast,
            true,
            new Setter(BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)),
            new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey))));
        triggers.Add(TemplateTree.CreateMultiDataTrigger([(highContrast, false), (mouseOver, true), (open, false)], new Setter(ForegroundProperty, ActiveForeground)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(highContrast, true), (mouseOver, true), (open, false)],
            new Setter(BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)),
            new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey))));
        triggers.Add(TemplateTree.CreateMultiDataTrigger([(highContrast, false), (focused, true), (open, false)], new Setter(ForegroundProperty, ActiveForeground)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(highContrast, true), (focused, true), (open, false)],
            new Setter(BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)),
            new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey))));
    }

    /// <summary>Creates a binding to a scroll offset of the scroll viewer around the items.</summary>
    /// <param name="offsetProperty">The offset property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateScrollOffsetBinding(DependencyProperty offsetProperty) =>
        new() { ElementName = SubMenuScrollViewerTemplatePartName, Path = new(offsetProperty) };

    /// <summary>Creates a frozen geometry.</summary>
    /// <param name="data">The path data.</param>
    /// <returns>The geometry.</returns>
    private static Geometry CreateGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the template of the menu item that shows the current filter, and seals it so that every thread can use it.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateCurrentFilterItemTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonMenuItem)) { Factory = CreateCurrentFilterItemTree };
        template.Seal();
        return template;
    }

    /// <summary>Builds the tree of the template of the item that shows the current filter: the header on the colors of the item.</summary>
    /// <param name="owner">The item.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateCurrentFilterItemTree(Control owner)
    {
        var border = new Border();
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(border, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        var presenter = new ContentPresenter();
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, HeaderedItemsControl.HeaderProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, HeaderedItemsControl.HeaderTemplateProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateSelectorProperty, owner, HeaderedItemsControl.HeaderTemplateSelectorProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentStringFormatProperty, owner, HeaderedItemsControl.HeaderStringFormatProperty);
        border.Child = presenter;
        return border;
    }

    /// <summary>Creates the template of the toggle button: the current filter beside the arrow, on the colors of the button.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateToggleButtonTemplate() => new(typeof(RibbonToggleButton)) { Factory = CreateToggleButtonTree };

    /// <summary>Builds the tree of the template of the toggle button.</summary>
    /// <param name="owner">The toggle button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateToggleButtonTree(Control owner)
    {
        var root = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(root);
        var outer = TemplateTree.Named(names, OuterBorderName, new Border { CornerRadius = new(TopCorner, TopCorner, 0, 0) });
        TemplateTree.Bind(outer, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(outer, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outer, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        var grid = new Grid();
        TemplateTree.Bind(grid, MarginProperty, owner, PaddingProperty);
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        var item = TemplateTree.Named(names, CurrentFilterItemTemplatePartName, new RibbonMenuItem { IsHitTestVisible = false, Focusable = false, Template = CurrentFilterItemTemplate });
        _ = grid.Children.Add(item);
        var text = TemplateTree.Named(names, TwoLineTextName, new RibbonTwoLineText
        {
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Left,
            LineHeight = LabelLineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            Margin = new(1),
        });
        Grid.SetColumn(text, 1);
        TemplateTree.Bind(text, RibbonTwoLineText.PathDataProperty, owner, RibbonTwoLineText.PathDataProperty);
        TemplateTree.Bind(text, RibbonTwoLineText.PathFillProperty, owner, ForegroundProperty);
        TemplateTree.Bind(text, RibbonTwoLineText.PathStrokeProperty, owner, ForegroundProperty);
        _ = grid.Children.Add(text);
        outer.Child = grid;
        _ = root.Children.Add(outer);
        return root;
    }

    /// <summary>Builds the tree of the default template: the toggle button with the popup of the drop down.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        mainGrid.ColumnDefinitions.Add(new());
        mainGrid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        _ = mainGrid.Children.Add(CreateToggleButton(owner, names));
        _ = mainGrid.Children.Add(CreatePopup(owner, names, mainGrid));
        return mainGrid;
    }

    /// <summary>Builds the toggle button that opens the drop down and shows the current filter, which takes the properties of the button.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The toggle button.</returns>
    private static RibbonToggleButton CreateToggleButton(Control owner, NameScope names)
    {
        var toggle = TemplateTree.Named(names, ToggleButtonTemplatePartName, new RibbonToggleButton { ClickMode = ClickMode.Press, BorderThickness = new(1) });
        toggle.SetTemplateResourceReference(TemplateProperty, ToggleButtonTemplateKey);
        RibbonTwoLineText.SetPathData(toggle, ArrowGeometry);
        TemplateTree.Bind(toggle, RibbonToggleButton.LabelProperty, owner, LabelProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.LargeImageSourceProperty, owner, LargeImageSourceProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.SmallImageSourceProperty, owner, SmallImageSourceProperty);
        TemplateTree.Bind(toggle, ForegroundProperty, owner, ForegroundProperty);
        TemplateTree.Bind(toggle, BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(toggle, BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.MouseOverBorderBrushProperty, owner, MouseOverBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.MouseOverBackgroundProperty, owner, MouseOverBackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.CheckedBorderBrushProperty, owner, PressedBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.CheckedBackgroundProperty, owner, PressedBackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.FocusedBorderBrushProperty, owner, FocusedBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.FocusedBackgroundProperty, owner, FocusedBackgroundProperty);
        TemplateTree.Bind(toggle, HorizontalContentAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        TemplateTree.Bind(toggle, PaddingProperty, owner, PaddingProperty);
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

        // The filters take the foreground of the gallery and not the white of the button.
        _ = popup.SetTemplateBinding(
            TextElement.ForegroundProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(RibbonGallery), 1), Path = new(ForegroundProperty) });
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

    /// <summary>Builds the borders of the popup around the items.</summary>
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
        innerBorder.Child = CreateScrollViewer(names, menuBorder, innerBorder);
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
        scrollViewer.SetTemplateResourceReference(StyleProperty, MenuScrollViewerKey);
        var presenter = TemplateTree.Named(names, ItemsPresenterTemplatePartName, new ItemsPresenter());
        KeyboardNavigation.SetTabNavigation(presenter, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(presenter, KeyboardNavigationMode.Cycle);
        Grid.SetIsSharedSizeScope(presenter, true);
        var content = new Grid();
        RenderOptions.SetClearTypeHint(content, ClearTypeHint.Enabled);
        var canvas = TemplateTree.Named(names, BackgroundCanvasName, new Canvas
        {
            Height = 0,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        });
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OpaqueRectName, menuBorder));
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OverlayRectName, innerBorder));
        _ = content.Children.Add(canvas);
        _ = content.Children.Add(presenter);
        scrollViewer.Content = content;
        return scrollViewer;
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
}
