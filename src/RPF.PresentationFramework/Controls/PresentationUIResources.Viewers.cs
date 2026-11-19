// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace System.Windows.Controls;

/// <content>The styles of the flow document page viewer, the page and two page views of the reader and the flow document reader.</content>
internal static partial class PresentationUIResources
{
    /// <summary>The name of the button that opens the find tool bar.</summary>
    private const string FindButtonName = "FindButton";

    /// <summary>The name of the panel of the page count and the page buttons.</summary>
    private const string PageNavigationName = "PageCountAndButtons";

    /// <summary>The name of the radio button of the page mode.</summary>
    private const string PageButtonName = "PageViewButton";

    /// <summary>The name of the radio button of the two page mode.</summary>
    private const string TwoPageButtonName = "TwoPageViewButton";

    /// <summary>The name of the radio button of the scroll mode.</summary>
    private const string ScrollButtonName = "ScrollViewButton";

    /// <summary>The group of the radio buttons of the viewing modes.</summary>
    private const string ViewingModeGroup = "ViewingMode";

    /// <summary>The width of the zoom slider.</summary>
    private const double SliderWidth = 100;

    /// <summary>The width of the gap between the two pages of the two page view.</summary>
    private const double TwoPageGap = 10;

    /// <summary>The outline of the icons of the viewing modes.</summary>
    private const string IconFrame = "0.5,0.5,19,19";

    /// <summary>The y position of the first line of text of an icon.</summary>
    private const double IconLineStart = 4.5;

    /// <summary>The distance between two lines of text of an icon.</summary>
    private const double IconLineStep = 2;

    /// <summary>The number of lines of text of an icon.</summary>
    private const int IconLineCount = 6;

    /// <summary>The x position of the center of the lens of the find icon.</summary>
    private const double FindLensX = 12;

    /// <summary>The y position of the center of the lens of the find icon.</summary>
    private const double FindLensY = 8;

    /// <summary>The radius of the outer circle of the lens of the find icon.</summary>
    private const double FindOuterRadius = 5;

    /// <summary>The radius of the inner circle of the lens of the find icon.</summary>
    private const double FindInnerRadius = 4;

    /// <summary>The margin to the left and right of the find button.</summary>
    private const double FindButtonMargin = 3;

    /// <summary>The corner radius of the outline of an icon.</summary>
    private const double IconCorner = 1;

    /// <summary>Gets the properties of the flow document page viewer that its tool bar binds to.</summary>
    private static ViewerProperties PageViewerProperties { get; } = new(
        FlowDocumentPageViewer.ZoomProperty,
        FlowDocumentPageViewer.MinZoomProperty,
        FlowDocumentPageViewer.MaxZoomProperty,
        FlowDocumentPageViewer.ZoomIncrementProperty,
        FlowDocumentPageViewer.CanIncreaseZoomProperty,
        FlowDocumentPageViewer.CanDecreaseZoomProperty,
        DocumentViewerBase.CanGoToNextPageProperty,
        DocumentViewerBase.CanGoToPreviousPageProperty,
        DocumentViewerBase.MasterPageNumberProperty,
        DocumentViewerBase.PageCountProperty,
        FlowDocumentPageViewer.IsInactiveSelectionHighlightEnabledProperty,
        FlowDocumentPageViewer.IsSelectionActiveProperty,
        FlowDocumentPageViewer.SelectionBrushProperty);

    /// <summary>Gets the properties of the flow document reader that its tool bar binds to.</summary>
    private static ViewerProperties ReaderProperties { get; } = new(
        FlowDocumentReader.ZoomProperty,
        FlowDocumentReader.MinZoomProperty,
        FlowDocumentReader.MaxZoomProperty,
        FlowDocumentReader.ZoomIncrementProperty,
        FlowDocumentReader.CanIncreaseZoomProperty,
        FlowDocumentReader.CanDecreaseZoomProperty,
        FlowDocumentReader.CanGoToNextPageProperty,
        FlowDocumentReader.CanGoToPreviousPageProperty,
        FlowDocumentReader.PageNumberProperty,
        FlowDocumentReader.PageCountProperty,
        FlowDocumentReader.IsInactiveSelectionHighlightEnabledProperty,
        FlowDocumentReader.IsSelectionActiveProperty,
        FlowDocumentReader.SelectionBrushProperty);

    /// <summary>Creates the style of the flow document page viewer: the page, with the page buttons, the page count and the zoom controls below it.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <returns>The style.</returns>
    private static Style CreatePageViewerStyle(ToolBarParts parts)
    {
        var properties = PageViewerProperties;
        var find = CreateFindHost(0);
        var zoom = new FrameworkElementFactory(typeof(Grid));
        zoom.SetValue(Grid.ColumnProperty, Third);
        zoom.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        zoom.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        zoom.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        zoom.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        zoom.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        zoom.AppendChild(CreateZoomButton(parts, false, 0, properties));
        zoom.AppendChild(CreateZoomSlider(parts, Second, properties));
        zoom.AppendChild(CreateZoomButton(parts, true, Third, properties));
        var toolBar = CreateToolBarGrid();
        toolBar.AppendChild(find);
        toolBar.AppendChild(CreatePageNavigation(parts, properties, null));
        toolBar.AppendChild(zoom);

        var page = new FrameworkElementFactory(typeof(DocumentPageView));
        page.SetValue(DocumentPageView.PageNumberProperty, 0);
        page.SetValue(DocumentViewerBase.IsMasterPageProperty, true);
        page.SetValue(KeyboardNavigation.TabIndexProperty, ContentTabIndex);
        page.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        page.SetValue(KeyboardNavigation.IsTabStopProperty, false);
        var decorator = new FrameworkElementFactory(typeof(AdornerDecorator));
        decorator.SetValue(UIElement.ClipToBoundsProperty, true);
        decorator.AppendChild(page);
        var content = CreateContentBorder();
        content.AppendChild(decorator);
        var root = new FrameworkElementFactory(typeof(DockPanel));
        root.SetValue(DockPanel.LastChildFillProperty, true);
        root.SetValue(FrameworkElement.LanguageProperty, XmlLanguage.GetLanguage(ToolBarLanguage));
        root.AppendChild(toolBar);
        root.AppendChild(content);

        var style = new Style(typeof(FlowDocumentPageViewer));
        AddViewerSetters(style, properties);
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local));
        style.Setters.Add(new Setter(Control.TemplateProperty, Seal(new ControlTemplate(typeof(FlowDocumentPageViewer)) { VisualTree = root })));
        return Seal(style);
    }

    /// <summary>Creates the border of the content of a viewer, which takes the padding as its margin and the content alignments as its alignments.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateContentBorder()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        Bind(border, FrameworkElement.MarginProperty, Control.PaddingProperty);
        Bind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        Bind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        Bind(border, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        Bind(border, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        return border;
    }

    /// <summary>Creates the grid of the tool bar below the content: the find host on the left, the page navigation in the middle and the zoom on the right.</summary>
    /// <returns>The factory of the grid.</returns>
    private static FrameworkElementFactory CreateToolBarGrid()
    {
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(DockPanel.DockProperty, Dock.Bottom);
        grid.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        Bind(grid, Panel.BackgroundProperty, Control.BackgroundProperty);
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        return grid;
    }

    /// <summary>Creates the host of the find tool bar.</summary>
    /// <param name="column">The column of the host, which is the first of the tool bar.</param>
    /// <returns>The factory of the host.</returns>
    private static FrameworkElementFactory CreateFindHost(int? column)
    {
        var host = new FrameworkElementFactory(typeof(Border), FindToolBarHostName);
        if (column is { } index)
        {
            host.SetValue(Grid.ColumnProperty, index);
        }

        host.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        host.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        host.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        return host;
    }

    /// <summary>Creates the style of the page viewer that the reader shows in page mode: the page alone.</summary>
    /// <returns>The style.</returns>
    private static Style CreatePageViewStyle()
    {
        var border = CreateContentBorder();
        border.AppendChild(CreatePageView(0, true));
        var decorator = new FrameworkElementFactory(typeof(AdornerDecorator));
        decorator.SetValue(UIElement.ClipToBoundsProperty, true);
        decorator.AppendChild(border);
        return CreateReaderViewStyle(decorator, false);
    }

    /// <summary>Creates the style of the page viewer that the reader shows in two page mode: two pages side by side with a gap.</summary>
    /// <returns>The style.</returns>
    private static Style CreateTwoPageViewStyle()
    {
        var first = CreateContentBorder();
        first.SetValue(Grid.ColumnProperty, 0);
        first.AppendChild(CreatePageView(0, true));
        var second = CreateContentBorder();
        second.SetValue(Grid.ColumnProperty, Third);
        second.AppendChild(CreatePageView(Second, false));
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(TwoPageGap)));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(first);
        grid.AppendChild(second);
        var decorator = new FrameworkElementFactory(typeof(AdornerDecorator));
        decorator.SetValue(UIElement.ClipToBoundsProperty, true);
        decorator.AppendChild(grid);
        return CreateReaderViewStyle(decorator, true);
    }

    /// <summary>Creates a page of the views of the reader.</summary>
    /// <param name="number">The number of the page relative to the master page.</param>
    /// <param name="master">Whether the page is the master page.</param>
    /// <returns>The factory of the page.</returns>
    private static FrameworkElementFactory CreatePageView(int number, bool master)
    {
        var page = new FrameworkElementFactory(typeof(DocumentPageView));
        page.SetValue(DocumentPageView.PageNumberProperty, number);
        page.SetValue(DocumentViewerBase.IsMasterPageProperty, master);
        page.SetValue(UIElement.ClipToBoundsProperty, true);
        return page;
    }

    /// <summary>Creates the style of a page viewer that the reader shows.</summary>
    /// <param name="root">The root of the template.</param>
    /// <param name="border">Whether the pages have a dark gray border.</param>
    /// <returns>The style.</returns>
    private static Style CreateReaderViewStyle(FrameworkElementFactory root, bool border)
    {
        var style = new Style(typeof(FlowDocumentPageViewer));
        AddViewerSetters(style, PageViewerProperties);
        if (border)
        {
            style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.DarkGray));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        }

        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.TemplateProperty, Seal(new ControlTemplate(typeof(FlowDocumentPageViewer)) { VisualTree = root })));
        return Seal(style);
    }

    /// <summary>Creates the style of the flow document reader: the find button, the page navigation, the viewing mode buttons and the zoom controls below the content.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <returns>The style.</returns>
    private static Style CreateReaderStyle(ToolBarParts parts)
    {
        var properties = ReaderProperties;
        var findPanel = new FrameworkElementFactory(typeof(StackPanel));
        findPanel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        findPanel.SetValue(Grid.ColumnProperty, 0);
        findPanel.AppendChild(CreateFindButton(parts));
        findPanel.AppendChild(CreateFindHost(null));

        var right = new FrameworkElementFactory(typeof(Grid));
        right.SetValue(Grid.ColumnProperty, Third);
        right.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        right.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        right.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        right.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        right.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        right.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        right.AppendChild(CreateViewingModeButtons(parts));
        right.AppendChild(CreateZoomButton(parts, false, Second, properties));
        right.AppendChild(CreateZoomSlider(parts, Third, properties));
        right.AppendChild(CreateZoomButton(parts, true, Fourth, properties));

        var toolBar = CreateToolBarGrid();
        toolBar.AppendChild(findPanel);
        toolBar.AppendChild(CreatePageNavigation(parts, properties, PageNavigationName));
        toolBar.AppendChild(right);

        var host = new FrameworkElementFactory(typeof(Border), ContentHostName);
        Bind(host, FrameworkElement.MarginProperty, Control.PaddingProperty);
        Bind(host, Border.BorderBrushProperty, Control.BorderBrushProperty);
        Bind(host, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        host.SetValue(KeyboardNavigation.TabIndexProperty, ContentTabIndex);
        host.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        host.SetValue(KeyboardNavigation.IsTabStopProperty, false);
        var content = new FrameworkElementFactory(typeof(Grid));
        content.AppendChild(host);
        var root = new FrameworkElementFactory(typeof(DockPanel));
        root.SetValue(DockPanel.LastChildFillProperty, true);
        root.SetValue(FrameworkElement.LanguageProperty, XmlLanguage.GetLanguage(ToolBarLanguage));
        root.AppendChild(toolBar);
        root.AppendChild(content);

        var template = new ControlTemplate(typeof(FlowDocumentReader)) { VisualTree = root };
        template.Triggers.Add(CreateTrigger(FlowDocumentReader.ViewingModeProperty, FlowDocumentReaderViewingMode.Page, new Setter(ToggleButton.IsCheckedProperty, true, PageButtonName)));
        template.Triggers.Add(CreateTrigger(FlowDocumentReader.ViewingModeProperty, FlowDocumentReaderViewingMode.TwoPage, new Setter(ToggleButton.IsCheckedProperty, true, TwoPageButtonName)));
        template.Triggers.Add(CreateTrigger(
            FlowDocumentReader.ViewingModeProperty,
            FlowDocumentReaderViewingMode.Scroll,
            new Setter(ToggleButton.IsCheckedProperty, true, ScrollButtonName),
            new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, PageNavigationName)));
        template.Triggers.Add(CreateTrigger(FlowDocumentReader.DocumentProperty, null, new Setter(UIElement.IsEnabledProperty, false, FindButtonName)));
        template.Triggers.Add(CreateTrigger(FlowDocumentReader.IsFindEnabledProperty, false, new Setter(UIElement.IsEnabledProperty, false, FindButtonName)));
        template.Seal();

        var style = new Style(typeof(FlowDocumentReader));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        var inactive = new MultiTrigger();
        inactive.Conditions.Add(new(properties.IsInactiveSelectionHighlightEnabled, true));
        inactive.Conditions.Add(new(properties.IsSelectionActive, false));
        inactive.Setters.Add(new Setter(properties.SelectionBrush, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        style.Triggers.Add(inactive);
        return Seal(style);
    }

    /// <summary>Creates the button that opens the find tool bar.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateFindButton(ToolBarParts parts)
    {
        var group = new GeometryGroup();
        group.Children.Add(CreateFrame());
        group.Children.Add(CreateLens(FindOuterRadius));
        group.Children.Add(CreateLens(FindInnerRadius));
        group.Children.Add(new LineGeometry(Point.Parse("2.5,16.5"), Point.Parse("9,10")));
        group.Children.Add(new LineGeometry(Point.Parse("3,17"), Point.Parse("9.5,10.5")));
        group.Children.Add(new LineGeometry(Point.Parse("3.5,17.5"), Point.Parse("10,11")));
        group.Freeze();
        var button = new FrameworkElementFactory(typeof(ToggleButton), FindButtonName);
        button.SetValue(ButtonBase.CommandProperty, ApplicationCommands.Find);
        button.SetValue(FrameworkElement.ToolTipProperty, "Find");
        button.SetValue(FrameworkElement.StyleProperty, parts.Toggle);
        button.SetValue(UIElement.FocusableProperty, false);
        button.SetValue(FrameworkElement.MarginProperty, new Thickness(FindButtonMargin, 0, FindButtonMargin, 0));
        button.AppendChild(CreateIcon(group));
        return button;
    }

    /// <summary>Creates the three radio buttons that switch the viewing mode.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <returns>The factory of the panel that holds them.</returns>
    private static FrameworkElementFactory CreateViewingModeButtons(ToolBarParts parts)
    {
        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        panel.AppendChild(CreateModeButton(parts, PageButtonName, FlowDocumentReaderViewingMode.Page, FlowDocumentReader.IsPageViewEnabledProperty, "Page Mode", CreatePageIcon()));
        panel.AppendChild(CreateModeButton(parts, TwoPageButtonName, FlowDocumentReaderViewingMode.TwoPage, FlowDocumentReader.IsTwoPageViewEnabledProperty, "Two Page Mode", CreateTwoPageIcon()));
        panel.AppendChild(CreateModeButton(parts, ScrollButtonName, FlowDocumentReaderViewingMode.Scroll, FlowDocumentReader.IsScrollViewEnabledProperty, "Scroll Mode", CreateScrollIcon()));
        return panel;
    }

    /// <summary>Creates the radio button of one viewing mode.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <param name="name">The name of the button.</param>
    /// <param name="mode">The viewing mode the button switches to.</param>
    /// <param name="enabled">The property of the reader that enables the button.</param>
    /// <param name="toolTip">The tool tip.</param>
    /// <param name="icon">The icon.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateModeButton(
        ToolBarParts parts,
        string name,
        FlowDocumentReaderViewingMode mode,
        DependencyProperty enabled,
        string toolTip,
        FrameworkElementFactory icon)
    {
        var button = new FrameworkElementFactory(typeof(RadioButton), name);
        button.SetValue(ButtonBase.CommandProperty, FlowDocumentReader.SwitchViewingModeCommand);
        button.SetValue(ButtonBase.CommandParameterProperty, mode);
        button.SetValue(RadioButton.GroupNameProperty, ViewingModeGroup);
        button.SetValue(FrameworkElement.StyleProperty, parts.Radio);
        Bind(button, UIElement.IsEnabledProperty, enabled);
        button.SetValue(FrameworkElement.ToolTipProperty, toolTip);
        button.AppendChild(icon);
        return button;
    }

    /// <summary>Creates the path of an icon, stroked with the foreground of the viewer.</summary>
    /// <param name="data">The geometry of the icon.</param>
    /// <returns>The factory of the path.</returns>
    private static FrameworkElementFactory CreateIcon(Geometry data)
    {
        var icon = new FrameworkElementFactory(typeof(ShapePath));
        Bind(icon, Shapes.Shape.StrokeProperty, Control.ForegroundProperty);
        icon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        icon.SetValue(ShapePath.DataProperty, data);
        return icon;
    }

    /// <summary>Creates a circle of the lens of the find icon.</summary>
    /// <param name="radius">The radius.</param>
    /// <returns>The geometry.</returns>
    private static EllipseGeometry CreateLens(double radius) => new(new Point(FindLensX, FindLensY), radius, radius);

    /// <summary>Creates the rounded outline that frames the icons.</summary>
    /// <returns>The geometry.</returns>
    private static RectangleGeometry CreateFrame() => new(Rect.Parse(IconFrame), IconCorner, IconCorner);

    /// <summary>Adds a page with lines of text to an icon.</summary>
    /// <param name="group">The geometry of the icon.</param>
    /// <param name="rectangle">The page the lines are on, as left, top, width and height.</param>
    private static void AddPage(GeometryGroup group, string rectangle)
    {
        var page = Rect.Parse(rectangle);
        group.Children.Add(new RectangleGeometry(page));
        for (var line = 0; line < IconLineCount; line++)
        {
            var y = IconLineStart + (line * IconLineStep);
            group.Children.Add(new LineGeometry(new(page.Left, y), new(page.Right, y)));
        }
    }

    /// <summary>Creates the icon of the page mode.</summary>
    /// <returns>The factory of the icon.</returns>
    private static FrameworkElementFactory CreatePageIcon()
    {
        var group = new GeometryGroup();
        group.Children.Add(CreateFrame());
        AddPage(group, "4.5,3.5,11,13");
        group.Freeze();
        return CreateIcon(group);
    }

    /// <summary>Creates the icon of the two page mode.</summary>
    /// <returns>The factory of the icon.</returns>
    private static FrameworkElementFactory CreateTwoPageIcon()
    {
        var group = new GeometryGroup();
        group.Children.Add(CreateFrame());
        AddPage(group, "3.5,3.5,5,13");
        AddPage(group, "11.5,3.5,5,13");
        group.Freeze();
        return CreateIcon(group);
    }

    /// <summary>Creates the icon of the scroll mode: one page and a scroll bar with two buttons.</summary>
    /// <returns>The factory of the icon.</returns>
    private static FrameworkElementFactory CreateScrollIcon()
    {
        var group = new GeometryGroup();
        group.Children.Add(CreateFrame());
        AddPage(group, "3.5,3.5,8,13");
        group.Children.Add(new RectangleGeometry(Rect.Parse("13.5,3.5,3,13")));
        group.Children.Add(new RectangleGeometry(Rect.Parse("14.5,4.5,1,3")));
        group.Children.Add(new RectangleGeometry(Rect.Parse("14.5,12.5,1,3")));
        group.Freeze();
        return CreateIcon(group);
    }
}
