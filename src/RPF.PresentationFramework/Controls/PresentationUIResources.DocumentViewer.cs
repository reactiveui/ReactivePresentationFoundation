// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls;

/// <content>The tool bar, the context menu and the button style of the document viewer.</content>
internal static partial class PresentationUIResources
{
    /// <summary>The identifier of the context menu of the document viewer.</summary>
    internal const string DocumentViewerContextMenuId = "PUIDocumentViewerContextMenu";

    /// <summary>The identifier of the style of the tool bar of the document viewer.</summary>
    internal const string DocumentViewerToolBarStyleId = "PUIDocumentViewerToolBarStyleKey";

    /// <summary>The identifier of the style of the buttons of the tool bar of the document viewer.</summary>
    internal const string DocumentViewerButtonStyleId = "PUIDocumentViewerButtonStyle";

    /// <summary>The size of a button of the tool bar of the document viewer.</summary>
    private const double ViewerButtonSize = 24;

    /// <summary>The margin of a button of the tool bar of the document viewer.</summary>
    private const double ViewerButtonMargin = 2;

    /// <summary>The margin around the glyph of a button of the tool bar of the document viewer.</summary>
    private const double ViewerGlyphMargin = 2;

    /// <summary>The margin of the style of the buttons of the tool bar, which the buttons of the tool bar override.</summary>
    private const string ViewerStyleMargin = "5,2,5,2";

    /// <summary>The opacity of the glyph of a disabled button.</summary>
    private const double ViewerDisabledOpacity = 0.3;

    /// <summary>The name of the border that shows the hover, focus and pressed state of a button.</summary>
    private const string ViewerTrimName = "TrimBorder";

    /// <summary>The name of the glyph of a button.</summary>
    private const string ViewerIconName = "ToolBarButtonIcon";

    /// <summary>The command parameter of the button that shows the pages at their actual size.</summary>
    private const string ActualSizeParameter = "100.0";

    /// <summary>The command parameter of the button that fits one page across.</summary>
    private const string OnePageParameter = "1";

    /// <summary>The command parameter of the button that fits two pages across.</summary>
    private const string TwoPageParameter = "2";

    /// <summary>The names, glyphs, tool tips and commands of the buttons of the tool bar of the document viewer, in order.</summary>
    private static readonly ViewerToolBarButton[] ViewerToolBarButtons =
    [
        new("PrintButton", PresentationUIGlyphs.PrintId, "Print (Ctrl+P)", ApplicationCommands.Print, null, false),
        new("CopyButton", PresentationUIGlyphs.CopyId, "Copy (Ctrl+C)", ApplicationCommands.Copy, null, true),
        new("ZoomInButton", PresentationUIGlyphs.ZoomInId, "Increase the size of the content (Ctrl +)", NavigationCommands.IncreaseZoom, null, false),
        new("ZoomOutButton", PresentationUIGlyphs.ZoomOutId, "Decrease the size of the content (Ctrl -)", NavigationCommands.DecreaseZoom, null, true),
        new("ActualSizeButton", PresentationUIGlyphs.ActualSizeId, "100% (Ctrl+1)", NavigationCommands.Zoom, ActualSizeParameter, false),
        new("PageWidthButton", PresentationUIGlyphs.PageWidthId, "Page Width (Ctrl+2)", DocumentViewer.FitToWidthCommand, null, false),
        new("WholePageButton", PresentationUIGlyphs.WholePageId, "Whole Page (Ctrl+3)", DocumentViewer.FitToMaxPagesAcrossCommand, OnePageParameter, false),
        new("TwoPagesButton", PresentationUIGlyphs.TwoPagesId, "Two Pages (Ctrl+4)", DocumentViewer.FitToMaxPagesAcrossCommand, TwoPageParameter, false),
    ];

    /// <summary>Adds the glyphs, the button style and the tool bar style of the document viewer to the dictionary.</summary>
    /// <param name="dictionary">The generic dictionary.</param>
    private static void AddDocumentViewerResources(ResourceDictionary dictionary)
    {
        dictionary.Add(Key(PresentationUIGlyphs.CopyId), PresentationUIGlyphs.CreateBrush(PresentationUIGlyphs.CopyId));
        dictionary.Add(Key(PresentationUIGlyphs.ZoomInId), PresentationUIGlyphs.CreateBrush(PresentationUIGlyphs.ZoomInId));
        dictionary.Add(Key(PresentationUIGlyphs.ZoomOutId), PresentationUIGlyphs.CreateBrush(PresentationUIGlyphs.ZoomOutId));
        dictionary.Add(Key(PresentationUIGlyphs.PrintId), PresentationUIGlyphs.CreateBrush(PresentationUIGlyphs.PrintId));
        dictionary.Add(Key(PresentationUIGlyphs.ActualSizeId), PresentationUIGlyphs.CreateBrush(PresentationUIGlyphs.ActualSizeId));
        dictionary.Add(Key(PresentationUIGlyphs.PageWidthId), PresentationUIGlyphs.CreateBrush(PresentationUIGlyphs.PageWidthId));
        dictionary.Add(Key(PresentationUIGlyphs.WholePageId), PresentationUIGlyphs.CreateBrush(PresentationUIGlyphs.WholePageId));
        dictionary.Add(Key(PresentationUIGlyphs.TwoPagesId), PresentationUIGlyphs.CreateBrush(PresentationUIGlyphs.TwoPagesId));
        dictionary.Add(Key(PresentationUIGlyphs.ThumbnailId), PresentationUIGlyphs.CreateBrush(PresentationUIGlyphs.ThumbnailId));
        dictionary.Add(Key(DocumentViewerButtonStyleId), CreateDocumentViewerButtonStyle());
        dictionary.Add(Key(DocumentViewerToolBarStyleId), CreateDocumentViewerToolBarStyle());
    }

    /// <summary>Creates the context menu of the document viewer: Copy, Find and the two zoom commands, which act on the element that the menu opened on.</summary>
    /// <returns>The menu.</returns>
    private static ContextMenu CreateDocumentViewerContextMenu()
    {
        var menu = new ContextMenu();
        _ = menu.Items.Add(CreateContextMenuItem(ApplicationCommands.Copy));
        _ = menu.Items.Add(CreateContextMenuItem(ApplicationCommands.Find));
        _ = menu.Items.Add(CreateContextMenuItem(NavigationCommands.IncreaseZoom));
        _ = menu.Items.Add(CreateContextMenuItem(NavigationCommands.DecreaseZoom));
        return menu;
    }

    /// <summary>Creates an item of the context menu that runs a command on the placement target of the menu.</summary>
    /// <param name="command">The command.</param>
    /// <returns>The item.</returns>
    private static MenuItem CreateContextMenuItem(RoutedUICommand command)
    {
        var item = new MenuItem { Command = command };
        _ = item.SetBinding(
            MenuItem.CommandTargetProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ContextMenu) }, Path = new(ContextMenu.PlacementTargetProperty) });
        return item;
    }

    /// <summary>Creates the style of the tool bar of the document viewer: a tool bar of buttons and separators that act on the document viewer.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDocumentViewerToolBarStyle()
    {
        var toolBar = new FrameworkElementFactory(typeof(ToolBar));
        toolBar.SetValue(FrameworkElement.LanguageProperty, XmlLanguage.GetLanguage(ToolBarLanguage));
        Bind(toolBar, UIElement.FocusableProperty, UIElement.FocusableProperty);
        toolBar.SetValue(ToolBarTray.IsLockedProperty, true);
        toolBar.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Continue);
        var tabIndex = 0;
        var separators = 0;
        foreach (var definition in ViewerToolBarButtons)
        {
            toolBar.AppendChild(CreateViewerToolBarButton(definition, tabIndex));
            tabIndex++;
            if (!definition.SeparatorAfter)
            {
                continue;
            }

            toolBar.AppendChild(new(typeof(Separator)));
            separators++;

            // The tab index skips a number behind the first separator, as the style of PresentationUI does.
            tabIndex += separators == 1 ? 1 : 0;
        }

        var style = new Style(typeof(ContentControl));
        style.Setters.Add(new Setter(Control.TemplateProperty, Seal(new ControlTemplate(typeof(ContentControl)) { VisualTree = toolBar })));
        return Seal(style);
    }

    /// <summary>Creates a button of the tool bar of the document viewer.</summary>
    /// <param name="definition">The glyph, tool tip and command of the button.</param>
    /// <param name="tabIndex">The tab index.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateViewerToolBarButton(ViewerToolBarButton definition, int tabIndex)
    {
        var button = new FrameworkElementFactory(typeof(Button), definition.Name);
        button.SetValue(FrameworkElement.StyleProperty, new DynamicResourceExtension(Key(DocumentViewerButtonStyleId)));
        button.SetValue(Control.BackgroundProperty, new DynamicResourceExtension(Key(definition.GlyphId)));
        button.SetValue(FrameworkElement.ToolTipProperty, definition.ToolTip);
        button.SetValue(ToolTipService.ShowOnDisabledProperty, true);
        button.SetValue(FrameworkElement.WidthProperty, ViewerButtonSize);
        button.SetValue(Control.PaddingProperty, new Thickness(ViewerButtonMargin));
        button.SetValue(FrameworkElement.MarginProperty, new Thickness(ViewerButtonMargin));
        button.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        button.SetValue(ButtonBase.CommandProperty, definition.Command);
        if (definition.Parameter is { } parameter)
        {
            button.SetValue(ButtonBase.CommandParameterProperty, parameter);
        }

        button.SetValue(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DocumentViewer) } });
        button.SetValue(Control.IsTabStopProperty, true);
        button.SetValue(KeyboardNavigation.TabIndexProperty, tabIndex);
        return button;
    }

    /// <summary>Creates the style of the buttons of the tool bar of the document viewer: a glyph in a border that takes the colors of the state of the button.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDocumentViewerButtonStyle()
    {
        var icon = new FrameworkElementFactory(typeof(Rectangle), ViewerIconName);
        Bind(icon, Shape.FillProperty, Control.BackgroundProperty);
        icon.SetValue(FrameworkElement.MarginProperty, new Thickness(ViewerGlyphMargin));
        var trim = new FrameworkElementFactory(typeof(Border), ViewerTrimName);
        trim.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        trim.AppendChild(icon);
        var grid = new FrameworkElementFactory(typeof(Grid));
        Bind(grid, FrameworkElement.WidthProperty, FrameworkElement.WidthProperty);
        Bind(grid, FrameworkElement.HeightProperty, FrameworkElement.HeightProperty);
        grid.AppendChild(trim);

        var hover = new Setter[]
        {
            new(Border.BackgroundProperty, CreateGradient(Colors.BlanchedAlmond, Colors.NavajoWhite), ViewerTrimName),
            new(Border.BorderBrushProperty, Brushes.Orange, ViewerTrimName),
        };
        var template = new ControlTemplate(typeof(Button)) { VisualTree = grid };
        template.Triggers.Add(CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(UIElement.OpacityProperty, ViewerDisabledOpacity, ViewerIconName)));
        template.Triggers.Add(CreateTrigger(UIElement.IsMouseOverProperty, true, hover));
        template.Triggers.Add(
            CreateTrigger(
                UIElement.IsFocusedProperty,
                true,
                new Setter(Border.BackgroundProperty, Brushes.LightBlue, ViewerTrimName),
                new Setter(Border.BorderBrushProperty, Brushes.DodgerBlue, ViewerTrimName)));
        var both = new MultiTrigger();
        both.Conditions.Add(new(UIElement.IsMouseOverProperty, true));
        both.Conditions.Add(new(UIElement.IsFocusedProperty, true));
        foreach (var setter in hover)
        {
            both.Setters.Add(setter);
        }

        template.Triggers.Add(both);
        template.Triggers.Add(
            CreateTrigger(
                ButtonBase.IsPressedProperty,
                true,
                new Setter(Border.BackgroundProperty, CreateGradient(Colors.Orange, Colors.NavajoWhite), ViewerTrimName),
                new Setter(Border.BorderBrushProperty, Brushes.Orange, ViewerTrimName)));
        template.Seal();

        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(UIElement.ClipToBoundsProperty, false));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, ViewerButtonSize));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, ViewerButtonSize));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, Margin(ViewerStyleMargin)));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, ParentBinding(UIElement.FocusableProperty, BindingMode.OneWay)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return Seal(style);
    }

    /// <summary>Creates a frozen vertical gradient of two colors.</summary>
    /// <param name="top">The color at the top.</param>
    /// <param name="bottom">The color at the bottom.</param>
    /// <returns>The brush.</returns>
    private static LinearGradientBrush CreateGradient(Color top, Color bottom)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        brush.GradientStops.Add(new(top, 0));
        brush.GradientStops.Add(new(bottom, 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>A button of the tool bar of the document viewer.</summary>
    /// <param name="Name">The name of the button in the template.</param>
    /// <param name="GlyphId">The identifier of the glyph brush.</param>
    /// <param name="ToolTip">The tool tip.</param>
    /// <param name="Command">The command.</param>
    /// <param name="Parameter">The command parameter, or null.</param>
    /// <param name="SeparatorAfter">Whether a separator follows the button.</param>
    private sealed record ViewerToolBarButton(string Name, string GlyphId, string ToolTip, RoutedUICommand Command, string? Parameter, bool SeparatorAfter);
}
