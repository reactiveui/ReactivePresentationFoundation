// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles that the dictionary of the Aero2 theme keeps under <see cref="SystemParameters.NavigationChromeStyleKey"/> and
/// <see cref="SystemParameters.NavigationChromeDownLevelStyleKey"/> for <see cref="NavigationWindow"/>, with the green round buttons and the drop down
/// menus they use.
/// </summary>
internal static class NavigationChromeStyles
{
    /// <summary>The key of the converter that lists the entries of a stack (U+00C8).</summary>
    internal const string ListConverterKey = "È";

    /// <summary>The key of the style of the items of the drop down menu (U+00C9).</summary>
    internal const string ItemStyleKey = "É";

    /// <summary>The key of the style of the menu item that drops down a stack (U+00CA).</summary>
    internal const string DropDownStyleKey = "Ê";

    /// <summary>The key of the arrow geometry of the drop down (U+00CB).</summary>
    internal const string DropDownArrowKey = "Ë";

    /// <summary>The key of the style of the menu that holds the drop down (U+00CC).</summary>
    internal const string MenuStyleKey = "Ì";

    /// <summary>The key of the style of the back button (U+00CD).</summary>
    internal const string BackButtonStyleKey = "Í";

    /// <summary>The key of the style of the forward button (U+00CE).</summary>
    internal const string ForwardButtonStyleKey = "Î";

    /// <summary>The key of the template that has no navigation bar (U+00CF).</summary>
    internal const string PlainTemplateKey = "Ï";

    /// <summary>The key of the template that has the navigation bar of the down level chrome (U+00D0).</summary>
    internal const string DownLevelTemplateKey = "Ð";

    /// <summary>The name of the menu item of a button.</summary>
    internal const string MenuItemName = "NavWinMenu";

    /// <summary>The name of the circle of a button.</summary>
    internal const string CircleName = "EllipseBackground";

    /// <summary>The name of the shine of a button.</summary>
    internal const string ShineName = "EllipseShine";

    /// <summary>The name of the arrow of a button.</summary>
    internal const string ArrowName = "Arrow";

    /// <summary>The name of the content presenter of the templates.</summary>
    private const string ContentPresenterName = "PART_NavWinCP";

    /// <summary>The name of the panel of the drop down.</summary>
    private const string PanelName = "Panel";

    /// <summary>The name of the popup of the drop down.</summary>
    private const string PopupName = "PART_Popup";

    /// <summary>The name of the shadow of the popup of the drop down.</summary>
    private const string ShadowName = "Shdw";

    /// <summary>The name of the border of the popup of the drop down.</summary>
    private const string SubMenuBorderName = "SubMenuBorder";

    /// <summary>The name of the scroll viewer of the popup of the drop down.</summary>
    private const string SubMenuScrollViewerName = "SubMenuScrollViewer";

    /// <summary>The start of a vertical gradient.</summary>
    private const string Top = "0,0";

    /// <summary>The end of a vertical gradient.</summary>
    private const string Bottom = "0,1";

    /// <summary>The path markup of the arrow of the back button.</summary>
    private const string BackArrowShape =
        "M0.5,20.468c0.002,0.34,0.036,0.679,0.102,1.013c0.032,0.162,0.092,0.312,0.139,0.468 c0.052,0.176,0.092,0.355,0.163,0.527c0.076,0.183,0.18,0.349,0.274,0"
        + ".521c0.073,0.132,0.131,0.27,0.216,0.397 c0.196,0.294,0.418,0.568,0.667,0.817l14.611,14.611c2.083,2.083,5.459,2.083,7.542,0c2.083-2.083,2.083-5.459,0-7"
        + ".542 l-5.509-5.509h23.791c2.945,0,5.333-2.388,5.333-5.333c0-2.946-2.388-5.333-5.333-5.333H18.732l5.509-5.509 c2.083-2.083,2.083-5.459,0-7.542c-2.083-2"
        + ".083-5.459-2.083-7.542,0L2.203,16.549c-0.043,0.04-0.095,0.07-0.136,0.111 c-0.002,0.002-0.005,0.003-0.007,0.006c-0.002,0.002-0.003,0.004-0.005,0.006c-0"
        + ".246,0.247-0.465,0.517-0.659,0.807 c-0.088,0.132-0.149,0.275-0.224,0.413c-0.092,0.167-0.192,0.328-0.266,0.505c-0.072,0.175-0.114,0.357-0.167,0.538 c-0"
        + ".045,0.153-0.104,0.299-0.135,0.458C0.536,19.732,0.5,20.075,0.5,20.419c0,0.006-0.002,0.012-0.002,0.019 C0.498,20.448,0.5,20.458,0.5,20.468z";

    /// <summary>The path markup of the arrow of the forward button.</summary>
    private const string ForwardArrowShape =
        "M47.82,20.407c-0.002-0.34-0.036-0.679-0.102-1.013c-0.032-0.162-0.092-0.312-0.139-0.468 c-0.052-0.176-0.092-0.355-0.163-0.527c-0.076-0.183-0.18-0.349-0"
        + ".274-0.521c-0.073-0.132-0.131-0.27-0.216-0.397 c-0.196-0.294-0.418-0.568-0.667-0.817L31.647,2.053c-2.083-2.083-5.459-2.083-7.542,0c-2.083,2.083-2.083,"
        + "5.459,0,7.542 l5.509,5.509H5.823c-2.945,0-5.333,2.388-5.333,5.333c0,2.946,2.388,5.333,5.333,5.333h23.765l-5.509,5.509 c-2.083,2.083-2.083,5.459,0,7.54"
        + "2c2.083,2.083,5.459,2.083,7.542,0l14.497-14.497c0.043-0.04,0.095-0.07,0.136-0.111 c0.002-0.002,0.005-0.003,0.007-0.006c0.002-0.002,0.003-0.004,0.005-0"
        + ".006c0.246-0.247,0.465-0.517,0.659-0.807 c0.088-0.132,0.149-0.275,0.224-0.413c0.092-0.167,0.192-0.328,0.266-0.505c0.072-0.175,0.114-0.357,0.167-0.538 "
        + "c0.045-0.153,0.104-0.299,0.135-0.458c0.067-0.339,0.103-0.682,0.104-1.026c0-0.006,0.002-0.012,0.002-0.019 C47.823,20.427,47.82,20.417,47.82,20.407z";

    /// <summary>The size of the grid of the circle of a button.</summary>
    private const double CircleSize = 50;

    /// <summary>The width of the drop down of a button.</summary>
    private const double DropDownWidth = 10;

    /// <summary>The width of a button of the bar.</summary>
    private const double ButtonWidth = 40;

    /// <summary>The height of the bar.</summary>
    private const double BarHeight = 30;

    /// <summary>The scale of the arrow of a button.</summary>
    private const double ArrowScale = 0.65;

    /// <summary>The thickness of the stroke of the circle, and the margin of the entries.</summary>
    private const double Thin = 2;

    /// <summary>The horizontal shift of the arrow of a back button.</summary>
    private const double BackShift = 11.5;

    /// <summary>The horizontal shift of the arrow of a forward button.</summary>
    private const double ForwardShift = 8.5;

    /// <summary>The vertical shift of the arrow.</summary>
    private const double ArrowTop = 10;

    /// <summary>The vertical shift of the arrow of a pressed button.</summary>
    private const double PressedTop = 12;

    /// <summary>Adds the styles and the templates to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(ListConverterKey, new JournalEntryListConverter());
        dictionary.Add(DropDownArrowKey, ThemeParts.CreateGeometry("M 0,0 L 3.5,4 L 7,0 Z"));
        dictionary.Add(ItemStyleKey, CreateItemStyle());
        dictionary.Add(DropDownStyleKey, CreateDropDownStyle(dictionary));
        dictionary.Add(MenuStyleKey, CreateMenuStyle());
        dictionary.Add(BackButtonStyleKey, CreateButtonStyle(dictionary, NavigationCommands.BrowseBack, BackArrowShape, false));
        dictionary.Add(ForwardButtonStyleKey, CreateButtonStyle(dictionary, NavigationCommands.BrowseForward, ForwardArrowShape, true));
        var plain = CreatePlainTemplate();
        dictionary.Add(PlainTemplateKey, plain);
        var downLevel = CreateDownLevelTemplate(dictionary);
        dictionary.Add(DownLevelTemplateKey, downLevel);
        dictionary.Add(SystemParameters.NavigationChromeStyleKey, CreateStyle(plain));
        var style = CreateStyle(downLevel);
        style.Triggers.Add(ThemeParts.CreateTrigger(NavigationWindow.ShowsNavigationUIProperty, false, new Setter(Control.TemplateProperty, plain)));
        dictionary.Add(SystemParameters.NavigationChromeDownLevelStyleKey, style);
    }

    /// <summary>Creates a style of a navigation window that has the colors of the system and a template.</summary>
    /// <param name="template">The template.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(ControlTemplate template)
    {
        var style = new Style(typeof(NavigationWindow));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates a border that takes the background and the border of the templated window.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateBorder()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        return border;
    }

    /// <summary>Creates the content presenter in an adorner decorator.</summary>
    /// <returns>The factory of the decorator.</returns>
    private static FrameworkElementFactory CreateContent()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), ContentPresenterName);
        presenter.SetValue(UIElement.ClipToBoundsProperty, true);
        var decorator = new FrameworkElementFactory(typeof(AdornerDecorator));
        decorator.AppendChild(presenter);
        return decorator;
    }

    /// <summary>Creates the template of a navigation window without a navigation bar.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreatePlainTemplate()
    {
        var border = CreateBorder();
        border.AppendChild(CreateContent());
        return new(typeof(NavigationWindow)) { VisualTree = border };
    }

    /// <summary>Creates the template of a navigation window with the bar of the down level chrome: two green buttons on a gray gradient.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the styles of the buttons.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDownLevelTemplate(ResourceDictionary dictionary)
    {
        var buttons = new FrameworkElementFactory(typeof(DockPanel));
        buttons.SetValue(DockPanel.LastChildFillProperty, false);
        buttons.AppendChild(CreateBarButton(dictionary[BackButtonStyleKey], NavigationWindow.CanGoBackProperty));
        buttons.AppendChild(CreateBarButton(dictionary[ForwardButtonStyleKey], NavigationWindow.CanGoForwardProperty));
        var bar = new FrameworkElementFactory(typeof(Grid));
        bar.SetValue(FrameworkElement.FlowDirectionProperty, PlatformCulture.FlowDirection);
        bar.SetValue(DockPanel.DockProperty, Dock.Top);
        bar.SetValue(FrameworkElement.HeightProperty, BarHeight);
        bar.SetValue(Panel.BackgroundProperty, ThemeParts.CreateStopsGradient(Top, "1,0", "silver 0; white 1"));
        bar.AppendChild(buttons);
        var content = new FrameworkElementFactory(typeof(Border));
        content.AppendChild(CreateContent());
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        dock.AppendChild(bar);
        dock.AppendChild(content);
        var border = CreateBorder();
        border.AppendChild(dock);
        return new(typeof(NavigationWindow)) { VisualTree = border };
    }

    /// <summary>Creates a button of the bar of the down level chrome.</summary>
    /// <param name="style">The style of the button.</param>
    /// <param name="enabled">The property of the window that enables the button.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateBarButton(object style, DependencyProperty enabled)
    {
        var button = new FrameworkElementFactory(typeof(Button));
        button.SetValue(FrameworkElement.StyleProperty, style);
        button.SetValue(DockPanel.DockProperty, Dock.Left);
        button.SetValue(FrameworkElement.WidthProperty, ButtonWidth);
        ThemeParts.TemplateBind(button, UIElement.IsEnabledProperty, enabled);
        return button;
    }

    /// <summary>Creates the style of an item of the drop down menu: the name of the entry, which navigates the journal with the item as parameter.</summary>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle()
    {
        var style = new Style(typeof(MenuItem));
        style.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new(JournalEntry.NameProperty) }));
        style.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));

        // The target is the window itself, so that the command does not depend on the focused element: a menu is a focus scope.
        style.Setters.Add(new Setter(
            MenuItem.CommandTargetProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) } }));
        style.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = new(RelativeSourceMode.Self) }));
        return style;
    }

    /// <summary>Creates the style of the menu item that drops down a stack: a small arrow, and a popup with the entries.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the geometry of the arrow.</param>
    /// <returns>The style.</returns>
    private static Style CreateDropDownStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(MenuItem));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0)));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var arrow = new FrameworkElementFactory(typeof(ShapePath), ArrowName);
        arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0 2 0 0"));
        arrow.SetValue(Shape.FillProperty, Brushes.White);
        arrow.SetValue(Shape.StrokeProperty, ThemeParts.CreateBrush("#AAAAAA"));
        arrow.SetValue(Shape.StrokeThicknessProperty, 1.0);
        arrow.SetValue(ShapePath.DataProperty, dictionary[DropDownArrowKey]);
        var panel = new FrameworkElementFactory(typeof(DockPanel), PanelName);
        panel.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        panel.AppendChild(CreatePopup());
        panel.AppendChild(arrow);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = panel };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            MenuItem.IsSuspendingPopupAnimationProperty,
            true,
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            MenuItem.IsHighlightedProperty,
            true,
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ArrowName),
            new Setter(Panel.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), PanelName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), ArrowName)));
        var shadow = new Trigger { SourceName = PopupName, Property = Popup.HasDropShadowProperty, Value = true };
        shadow.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,0,5,5"), ShadowName));
        shadow.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, (Color)ColorConverter.ConvertFromString("#71000000")!, ShadowName));
        template.Triggers.Add(shadow);
        template.Triggers.Add(MenuStyles.CreateScrollingTrigger(SubMenuScrollViewerName));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the popup of the drop down: a shadow around a border around a scroll viewer around the entries.</summary>
    /// <returns>The factory of the popup.</returns>
    private static FrameworkElementFactory CreatePopup()
    {
        var items = new FrameworkElementFactory(typeof(ItemsPresenter), nameof(ItemsPresenter));
        items.SetValue(FrameworkElement.MarginProperty, new Thickness(Thin));
        items.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        items.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        grid.AppendChild(MenuStyles.CreateOpaqueCanvas(SubMenuBorderName));
        grid.AppendChild(items);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), SubMenuScrollViewerName);
        viewer.SetResourceReference(FrameworkElement.StyleProperty, MenuStyles.ScrollViewerKey);
        viewer.AppendChild(grid);
        var border = new FrameworkElementFactory(typeof(Border), SubMenuBorderName);
        border.SetResourceReference(Border.BackgroundProperty, SystemColors.MenuBrushKey);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetResourceReference(Border.BorderBrushProperty, SystemColors.ActiveBorderBrushKey);
        border.AppendChild(viewer);
        var shadow = new FrameworkElementFactory(typeof(SystemDropShadowChrome), ShadowName);
        shadow.SetValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        shadow.AppendChild(border);
        var popup = new FrameworkElementFactory(typeof(Popup), PopupName);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetBinding(Popup.IsOpenProperty, ThemeParts.CreateTemplatedParentBinding(MenuItem.IsSubmenuOpenProperty));
        popup.SetValue(UIElement.FocusableProperty, false);
        popup.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup.AppendChild(shadow);
        return popup;
    }

    /// <summary>Creates the style of the menu that holds the drop down: the items in a dock panel, and no chrome.</summary>
    /// <returns>The style.</returns>
    private static Style CreateMenuStyle()
    {
        var style = new Style(typeof(Menu));
        var panel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(DockPanel)));
        panel.Seal();
        style.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, panel));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        style.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style.Setters.Add(new Setter(Menu.IsMainMenuProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Menu)) { VisualTree = new(typeof(ItemsPresenter)) }));
        return style;
    }

    /// <summary>Creates a line of one pixel of the frame of a button.</summary>
    /// <param name="name">The name of the line.</param>
    /// <param name="dock">The side the line sits at.</param>
    /// <param name="brushKey">The key of the system brush of the line.</param>
    /// <returns>The factory of the line.</returns>
    private static FrameworkElementFactory CreateEdge(string name, Dock dock, object brushKey)
    {
        var edge = new FrameworkElementFactory(typeof(Rectangle), name);
        edge.SetValue(DockPanel.DockProperty, dock);
        edge.SetValue(dock is Dock.Left or Dock.Right ? FrameworkElement.WidthProperty : FrameworkElement.HeightProperty, 1.0);
        edge.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        edge.SetResourceReference(Shape.FillProperty, brushKey);
        return edge;
    }

    /// <summary>Adds the lines of the frame of a button: dark right and bottom, light left and top.</summary>
    /// <param name="parent">The dock panel that gets the lines.</param>
    /// <param name="suffix">The digit that ends the names of the lines.</param>
    private static void AddEdges(FrameworkElementFactory parent, string suffix)
    {
        parent.AppendChild(CreateEdge($"R{suffix}", Dock.Right, SystemColors.ControlDarkDarkBrushKey));
        parent.AppendChild(CreateEdge($"B{suffix}", Dock.Bottom, SystemColors.ControlDarkDarkBrushKey));
        parent.AppendChild(CreateEdge($"L{suffix}", Dock.Left, SystemColors.ControlLightLightBrushKey));
        parent.AppendChild(CreateEdge($"T{suffix}", Dock.Top, SystemColors.ControlLightLightBrushKey));
    }

    /// <summary>Creates a transform group of a scale and a translation.</summary>
    /// <param name="x">The horizontal translation.</param>
    /// <param name="y">The vertical translation.</param>
    /// <returns>The frozen transform.</returns>
    private static TransformGroup CreateArrowTransform(double x, double y)
    {
        var group = new TransformGroup();
        group.Children.Add(new ScaleTransform(ArrowScale, ArrowScale));
        group.Children.Add(new TranslateTransform(x, y));
        group.Freeze();
        return group;
    }

    /// <summary>Creates the viewbox of the circle of a button: the round fill, the shine and the arrow.</summary>
    /// <param name="shape">The path markup of the arrow.</param>
    /// <param name="forward">Whether the button goes forward.</param>
    /// <returns>The factory of the viewbox.</returns>
    private static FrameworkElementFactory CreateCircle(string shape, bool forward)
    {
        var circle = new FrameworkElementFactory(typeof(Ellipse), CircleName);
        circle.SetValue(UIElement.OpacityProperty, 1.0);
        circle.SetValue(Shape.StrokeThicknessProperty, Thin);
        circle.SetValue(Shape.FillProperty, ThemeParts.CreateStopsGradient(Top, Bottom, "#B3E2A2 0; #25B40E 1"));
        circle.SetValue(Shape.StrokeProperty, ThemeParts.CreateStopsGradient(Top, Bottom, "black 0; #ccffffff 1"));
        var shine = new FrameworkElementFactory(typeof(Ellipse), ShineName);
        shine.SetValue(Shape.StrokeProperty, Brushes.Transparent);
        shine.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(forward ? "5,3,5,15" : "5,5,5,15"));
        shine.SetValue(Shape.FillProperty, ThemeParts.CreateStopsGradient(Top, Bottom, "#aaffffff 0; transparent 1"));
        var arrow = new FrameworkElementFactory(typeof(ShapePath), ArrowName);
        arrow.SetValue(Shape.FillProperty, Brushes.White);
        arrow.SetValue(Shape.StrokeProperty, ThemeParts.CreateBrush("#086403"));
        arrow.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(shape));
        arrow.SetValue(UIElement.RenderTransformProperty, CreateArrowTransform(forward ? ForwardShift : BackShift, ArrowTop));
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(FrameworkElement.WidthProperty, CircleSize);
        grid.SetValue(FrameworkElement.HeightProperty, CircleSize);
        grid.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("15,0,0,0"));
        grid.AppendChild(circle);
        grid.AppendChild(shine);
        grid.AppendChild(arrow);
        var box = new FrameworkElementFactory(typeof(Viewbox));
        box.SetValue(Grid.ColumnProperty, 0);
        box.SetValue(Grid.RowProperty, 0);
        box.AppendChild(grid);
        return box;
    }

    /// <summary>Creates the part of a button that drops down the stack of the window.</summary>
    /// <param name="stack">The property of the window that holds the stack.</param>
    /// <param name="dictionary">The theme dictionary, which holds the styles and the converter.</param>
    /// <returns>The factory of the part.</returns>
    private static FrameworkElementFactory CreateStackMenu(DependencyProperty stack, ResourceDictionary dictionary)
    {
        var item = new FrameworkElementFactory(typeof(MenuItem), MenuItemName);
        item.SetValue(FrameworkElement.StyleProperty, dictionary[DropDownStyleKey]);
        item.SetValue(ItemsControl.ItemContainerStyleProperty, dictionary[ItemStyleKey]);
        item.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(stack),
                Converter = (IValueConverter)dictionary[ListConverterKey],
                Mode = BindingMode.OneTime,
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
            });
        item.SetBinding(MenuItem.IsSubmenuOpenProperty, ThemeParts.CreateTemplatedParentBinding(MenuItem.IsSubmenuOpenProperty, BindingMode.TwoWay));
        var menu = new FrameworkElementFactory(typeof(Menu));
        menu.SetValue(FrameworkElement.StyleProperty, dictionary[MenuStyleKey]);
        menu.AppendChild(item);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(FrameworkElement.WidthProperty, DropDownWidth);
        grid.AppendChild(menu);
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        dock.SetValue(Grid.ColumnProperty, 1);
        dock.SetValue(Grid.RowProperty, 0);
        AddEdges(dock, "2");
        dock.AppendChild(grid);
        return dock;
    }

    /// <summary>Creates the setters of a trigger that fills the circle of a button with the green gradient of the hot and pressed states.</summary>
    /// <param name="setters">The other setters of the trigger.</param>
    /// <returns>The setters, with the filling of the circle first.</returns>
    private static Setter[] CreateCircleFill(params Setter[] setters)
    {
        var all = new Setter[setters.Length + 1];
        all[0] = new(Shape.FillProperty, ThemeParts.CreateStopsGradient(Top, Bottom, "#25B40E 0; #086403 1"), CircleName);
        Array.Copy(setters, 0, all, 1, setters.Length);
        return all;
    }

    /// <summary>Creates the style of the back or the forward button: a green circle with an arrow, and the drop down of a stack beside it.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the styles and the converter.</param>
    /// <param name="command">The command of the button.</param>
    /// <param name="shape">The path markup of the arrow.</param>
    /// <param name="forward">Whether the button goes forward.</param>
    /// <returns>The style.</returns>
    private static Style CreateButtonStyle(ResourceDictionary dictionary, RoutedUICommand command, string shape, bool forward)
    {
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0)));
        style.Setters.Add(new Setter(UIElement.IsEnabledProperty, false));
        style.Setters.Add(new Setter(ButtonBase.CommandProperty, command));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var content = new FrameworkElementFactory(typeof(Grid));
        var star = new FrameworkElementFactory(typeof(ColumnDefinition));
        star.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        var auto = new FrameworkElementFactory(typeof(ColumnDefinition));
        auto.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        var row = new FrameworkElementFactory(typeof(RowDefinition));
        row.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        content.AppendChild(star);
        content.AppendChild(auto);
        content.AppendChild(row);
        content.AppendChild(CreateCircle(shape, forward));
        content.AppendChild(CreateStackMenu(forward ? NavigationWindow.ForwardStackProperty : NavigationWindow.BackStackProperty, dictionary));
        var root = new FrameworkElementFactory(typeof(DockPanel));
        AddEdges(root, "1");
        root.AppendChild(content);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = root };
        AddButtonTriggers(template);
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Adds the triggers of a button: disabled, under the pointer, pressed, and with the drop down open.</summary>
    /// <param name="template">The template of the button.</param>
    private static void AddButtonTriggers(ControlTemplate template)
    {
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Shape.FillProperty, ThemeParts.CreateStopsGradient(Top, Bottom, "white 0; gray 1"), CircleName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(UIElement.IsMouseOverProperty, true), new(UIElement.IsEnabledProperty, true)],
            CreateCircleFill(
                new Setter(Control.BackgroundProperty, Brushes.Transparent, MenuItemName),
                new Setter(UIElement.VisibilityProperty, Visibility.Visible, "L1"),
                new Setter(UIElement.VisibilityProperty, Visibility.Visible, "R1"),
                new Setter(UIElement.VisibilityProperty, Visibility.Visible, "T1"),
                new Setter(UIElement.VisibilityProperty, Visibility.Visible, "B1"))));
        var shineShift = new TranslateTransform(0, Thin);
        shineShift.Freeze();
        template.Triggers.Add(ThemeParts.CreateTrigger(
            ButtonBase.IsPressedProperty,
            true,
            CreateCircleFill(
                new Setter(UIElement.RenderTransformProperty, CreateArrowTransform(ArrowTop, PressedTop), ArrowName),
                new Setter(UIElement.RenderTransformProperty, shineShift, ShineName))));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            MenuItem.IsSubmenuOpenProperty,
            true,
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, "L2"),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, "R2"),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, "T2"),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, "B2")));
    }
}
