// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/MS/Internal/Documents/FindToolBar.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace System.Windows.Controls;

/// <content>The styles and brushes of the controls inside the find tool bar of the document viewers.</content>
internal static partial class PresentationUIResources
{
    /// <summary>The name of the border that shows the hover and focus state of a button of the find tool bar.</summary>
    private const string TrimBorderName = "TrimBorder";

    /// <summary>The name of the content of a button of the find tool bar.</summary>
    private const string ButtonContentName = "ButtonContent";

    /// <summary>The name of the icon of the options menu item.</summary>
    private const string OptionsIconName = "FindOptionsIcon";

    /// <summary>The name of the popup that shows the submenu of the options menu item.</summary>
    private const string SubMenuPopupName = "PART_Popup";

    /// <summary>The opacity of a disabled icon.</summary>
    private const double DisabledIconOpacity = 0.3;

    /// <summary>The width of a button of the find tool bar.</summary>
    private const double FindButtonWidth = 15;

    /// <summary>The height of a button of the find tool bar.</summary>
    private const double FindButtonHeight = 18;

    /// <summary>The width of the text of the label that prompts for the search text.</summary>
    private const double FindLabelWidth = 180;

    /// <summary>The width of the canvas of the arrow of the options menu item.</summary>
    private const double OptionsIconWidth = 5;

    /// <summary>The height of the canvas of the arrow of the options menu item.</summary>
    private const double OptionsIconHeight = 4;

    /// <summary>The padding of the items of the options menu.</summary>
    private const double OptionsItemsPadding = 2;

    /// <summary>The x position of the start and the end of the arrow gradient, which WPF gives in the units of its bitmap.</summary>
    private const double ArrowGradientX = 378.5;

    /// <summary>The offset of the first stop of the arrow gradient.</summary>
    private const double ArrowFirstStop = 0.005618;

    /// <summary>The offset of the second stop of the arrow gradient.</summary>
    private const double ArrowSecondStop = 0.511236;

    /// <summary>The width of the box of the search text.</summary>
    private const double FindTextWidth = 183;

    /// <summary>The offset of the second stop of the gradient of a focused button.</summary>
    private const double FocusSecondStop = 0.3;

    /// <summary>The offset of the third stop of the gradient of a focused button.</summary>
    private const double FocusThirdStop = 0.85;

    /// <summary>The margin of the label of the search text.</summary>
    private const string FindLabelMargin = "3,0,0,0";

    /// <summary>The margin of the options menu item.</summary>
    private const string OptionsItemMargin = "0,0,1,0";

    /// <summary>Gets the key of the style of the menu scroll viewer of the theme.</summary>
    private static ComponentResourceKey MenuScrollViewerKey { get; } = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>Creates the arrow brush of the find buttons.</summary>
    /// <returns>The frozen brush.</returns>
    internal static LinearGradientBrush CreateFindArrowBrush()
    {
        var brush = new LinearGradientBrush { StartPoint = new(ArrowGradientX, 0), EndPoint = new(ArrowGradientX, 1) };
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString("#ff00cfff")!, ArrowFirstStop));
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString("#ff005fb5")!, ArrowSecondStop));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the styles of the controls of the find tool bar.</summary>
    /// <returns>The styles.</returns>
    internal static FindToolBarStyles CreateFindToolBarStyles()
    {
        var focus = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        focus.GradientStops.Add(new(SystemColors.ControlLightLightColor, 0));
        focus.GradientStops.Add(new(SystemColors.ControlLightColor, FocusSecondStop));
        focus.GradientStops.Add(new(SystemColors.ControlColor, FocusThirdStop));
        focus.Freeze();
        var pressed = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        pressed.GradientStops.Add(new(SystemColors.ControlLightColor, 0));
        pressed.GradientStops.Add(new(SystemColors.ControlLightLightColor, FocusSecondStop));
        pressed.GradientStops.Add(new(SystemColors.ControlLightColor, FocusThirdStop));
        pressed.Freeze();
        var border = SystemColors.ControlDarkBrush;
        return new(
            CreateFindButtonStyle(focus, pressed, border),
            CreateFindLabelStyle(),
            CreateFindTextBoxStyle(),
            CreateOptionsMenuItemStyle(focus, pressed, border));
    }

    /// <summary>Creates the root of a button of the find tool bar: a margin and padding around a grid with the trim border that holds the content.</summary>
    /// <param name="content">The content of the trim border.</param>
    /// <param name="popup">The popup that sits beside the trim border, or null.</param>
    /// <returns>The factory of the root.</returns>
    private static FrameworkElementFactory CreateTrimBorder(FrameworkElementFactory content, FrameworkElementFactory? popup)
    {
        var trim = new FrameworkElementFactory(typeof(Border), TrimBorderName);
        trim.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        trim.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        trim.AppendChild(content);
        var grid = new FrameworkElementFactory(typeof(Grid));
        Bind(grid, FrameworkElement.WidthProperty, FrameworkElement.WidthProperty);
        Bind(grid, FrameworkElement.HeightProperty, FrameworkElement.HeightProperty);
        grid.AppendChild(trim);
        if (popup is not null)
        {
            grid.AppendChild(popup);
        }

        var outer = new FrameworkElementFactory(typeof(Border));
        outer.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        Bind(outer, FrameworkElement.MarginProperty, FrameworkElement.MarginProperty);
        Bind(outer, Border.PaddingProperty, Control.PaddingProperty);
        outer.AppendChild(grid);
        return outer;
    }

    /// <summary>Adds the triggers that draw the hover, focus and pressed state of a button of the find tool bar.</summary>
    /// <param name="template">The template.</param>
    /// <param name="focus">The brush of a hovered or focused button.</param>
    /// <param name="pressed">The brush of a pressed button.</param>
    /// <param name="border">The brush of the border of a hovered, focused or pressed button.</param>
    /// <param name="disabledName">The name of the part that fades while the control is disabled.</param>
    private static void AddFindStateTriggers(ControlTemplate template, Brush focus, Brush pressed, Brush border, string disabledName)
    {
        template.Triggers.Add(CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(UIElement.OpacityProperty, DisabledIconOpacity, disabledName)));
        template.Triggers.Add(CreateTrigger(UIElement.IsMouseOverProperty, true, Trim(focus, border)));
        template.Triggers.Add(CreateTrigger(UIElement.IsKeyboardFocusedProperty, true, Trim(focus, border)));
        var both = new MultiTrigger();
        both.Conditions.Add(new(UIElement.IsMouseOverProperty, true));
        both.Conditions.Add(new(UIElement.IsKeyboardFocusedProperty, true));
        foreach (var setter in Trim(focus, border))
        {
            both.Setters.Add(setter);
        }

        template.Triggers.Add(both);
        template.Triggers.Add(CreateTrigger(ButtonBase.IsPressedProperty, true, Trim(pressed, border)));
    }

    /// <summary>Creates the setters that color the trim border of a button.</summary>
    /// <param name="background">The background.</param>
    /// <param name="border">The border brush.</param>
    /// <returns>The setters.</returns>
    private static Setter[] Trim(Brush background, Brush border) =>
        [new(Border.BackgroundProperty, background, TrimBorderName), new(Border.BorderBrushProperty, border, TrimBorderName)];

    /// <summary>Creates the style of the buttons of the find tool bar: a small flat button that shows a border and a gradient while it is hovered or focused.</summary>
    /// <param name="focus">The brush of a hovered or focused button.</param>
    /// <param name="pressed">The brush of a pressed button.</param>
    /// <param name="border">The brush of the border of a hovered, focused or pressed button.</param>
    /// <returns>The style.</returns>
    private static Style CreateFindButtonStyle(Brush focus, Brush pressed, Brush border)
    {
        var template = new ControlTemplate(typeof(Button)) { VisualTree = CreateTrimBorder(new(typeof(ContentPresenter), ButtonContentName), null) };
        AddFindStateTriggers(template, focus, pressed, border, ButtonContentName);
        template.Seal();
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, FindButtonWidth));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, FindButtonHeight));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return Seal(style);
    }

    /// <summary>Creates the style of the label that prompts for the search text.</summary>
    /// <returns>The style.</returns>
    private static Style CreateFindLabelStyle()
    {
        var style = new Style(typeof(Label));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, Margin(FindLabelMargin)));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, FindLabelWidth));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        return Seal(style);
    }

    /// <summary>Creates the style of the box of the search text: borderless, on the background of the tool bar.</summary>
    /// <returns>The style.</returns>
    private static Style CreateFindTextBoxStyle()
    {
        var style = new Style(typeof(TextBox));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0)));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, FindTextWidth));
        style.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        return Seal(style);
    }

    /// <summary>Creates the style of the options menu item: a small arrow button that opens the menu of the search options below it.</summary>
    /// <param name="focus">The brush of a hovered or focused item.</param>
    /// <param name="pressed">The brush of a pressed item.</param>
    /// <param name="border">The brush of the border of a hovered, focused or pressed item.</param>
    /// <returns>The style.</returns>
    private static Style CreateOptionsMenuItemStyle(Brush focus, Brush pressed, Brush border)
    {
        var icon = new FrameworkElementFactory(typeof(ShapePath), OptionsIconName);
        icon.SetValue(ShapePath.FillProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey));
        icon.SetValue(ShapePath.DataProperty, CreateGeometry("F1 M -2,0 L 5,0 L 1.5,4"));
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.SetValue(FrameworkElement.WidthProperty, OptionsIconWidth);
        canvas.SetValue(FrameworkElement.HeightProperty, OptionsIconHeight);
        canvas.AppendChild(icon);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = CreateTrimBorder(canvas, CreateSubMenuPopup()) };
        AddFindStateTriggers(template, focus, pressed, border, OptionsIconName);
        template.Seal();
        var style = new Style(typeof(MenuItem));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, FindButtonWidth));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, FindButtonHeight));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, Margin(OptionsItemMargin)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return Seal(style);
    }

    /// <summary>Creates the popup that shows the items of the options menu item below it.</summary>
    /// <returns>The factory of the popup.</returns>
    private static FrameworkElementFactory CreateSubMenuPopup()
    {
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        items.SetValue(FrameworkElement.MarginProperty, new Thickness(OptionsItemsPadding));
        var scroll = new FrameworkElementFactory(typeof(ScrollViewer));
        scroll.SetValue(FrameworkElement.MarginProperty, new Thickness(1));
        scroll.SetValue(ScrollViewer.CanContentScrollProperty, true);
        scroll.SetValue(FrameworkElement.StyleProperty, new DynamicResourceExtension(MenuScrollViewerKey));
        scroll.AppendChild(items);
        var edge = new FrameworkElementFactory(typeof(Border));
        edge.SetValue(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey));
        edge.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        edge.SetValue(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey));
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.AppendChild(edge);
        grid.AppendChild(scroll);
        var popup = new FrameworkElementFactory(typeof(Popup), SubMenuPopupName);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(Popup.PlacementProperty, Primitives.PlacementMode.Bottom);
        popup.SetValue(Popup.IsOpenProperty, ParentBinding(MenuItem.IsSubmenuOpenProperty));
        popup.SetValue(UIElement.FocusableProperty, false);
        popup.AppendChild(grid);
        return popup;
    }

    /// <summary>The styles of the controls of the find tool bar.</summary>
    /// <param name="Button">The style of the find buttons.</param>
    /// <param name="Label">The style of the label that prompts for the search text.</param>
    /// <param name="TextBox">The style of the box of the search text.</param>
    /// <param name="OptionsMenuItem">The style of the options menu item.</param>
    internal sealed record FindToolBarStyles(Style Button, Style Label, Style TextBox, Style OptionsMenuItem);
}
