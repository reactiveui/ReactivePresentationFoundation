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
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>The styles of the Aero2 theme dictionary for <see cref="DocumentViewer"/> and for the container of one page of its page grid.</summary>
internal static class DocumentViewerStyles
{
    /// <summary>The name of the scroll viewer that shows the pages.</summary>
    internal const string ContentHostName = "PART_ContentHost";

    /// <summary>The name of the content control that holds the find tool bar.</summary>
    internal const string FindToolBarHostName = "PART_FindToolBarHost";

    /// <summary>The resource id of the style of the container of a page that shows a border.</summary>
    internal const string PageContainerResourceId = "DocumentGridPageContainerWithBorder";

    /// <summary>The key of the second brush of the tool bar of the viewer (U+011C), which fades from right to left.</summary>
    internal const string ToolBarSideGradientKey = "Ĝ";

    /// <summary>The height of the shadow below the tool bar.</summary>
    private const double ShadowHeight = 10;

    /// <summary>The size of the shadow and the gap on the right and below the page.</summary>
    private const double PageShadowSize = 5;

    /// <summary>The opacity of the shadow of the page.</summary>
    private const double PageShadowOpacity = 0.35;

    /// <summary>The row of the tool bar and the tab index of its host.</summary>
    private const int FirstIndex = 0;

    /// <summary>The row of the content, the tab index of the scroll viewer, and the middle row and column of a page container.</summary>
    private const int SecondIndex = 1;

    /// <summary>The row of the find tool bar, its tab index, and the last row and column of a page container.</summary>
    private const int ThirdIndex = 2;

    /// <summary>Gets the key of the brush of the tool bar of the viewer, which fades down from the inactive caption colors.</summary>
    internal static ComponentResourceKey ToolBarGradientKey { get; } = new(typeof(FrameworkElement), "DocumentViewerToolBarGradient");

    /// <summary>Gets the key of the context menu of the document viewer, which is a resource of PresentationUI.</summary>
    internal static ComponentResourceKey ContextMenuKey { get; } = new(typeof(PresentationUIStyleResources), "PUIDocumentViewerContextMenu");

    /// <summary>Gets the key of the style of the tool bar of the document viewer, which is a resource of PresentationUI.</summary>
    internal static ComponentResourceKey ToolBarStyleKey { get; } = new(typeof(PresentationUIStyleResources), "PUIDocumentViewerToolBarStyleKey");

    /// <summary>Gets the key of the style of the container of a page that shows a border.</summary>
    internal static ComponentResourceKey PageContainerKey { get; } = new(typeof(FrameworkElement), PageContainerResourceId);

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(ToolBarGradientKey, CreateToolBarGradient("0,0", "0,1", 0, 1));
        dictionary.Add(ToolBarSideGradientKey, CreateToolBarGradient("0,0", "1,0", 1, 0));
        dictionary.Add(new DataTemplateKey(typeof(FlowDocument)), CreateDocumentTemplate(typeof(FlowDocument), typeof(FlowDocumentReader), FlowDocumentReader.DocumentProperty));
        dictionary.Add(new DataTemplateKey(typeof(FixedDocument)), CreateDocumentTemplate(typeof(FixedDocument), typeof(DocumentViewer), DocumentViewerBase.DocumentProperty));
        dictionary.Add(
            new DataTemplateKey(typeof(FixedDocumentSequence)),
            CreateDocumentTemplate(typeof(FixedDocumentSequence), typeof(DocumentViewer), DocumentViewerBase.DocumentProperty));
        dictionary.Add(typeof(DocumentViewer), CreateDocumentViewerStyle());
        dictionary.Add(PageContainerKey, CreatePageContainerStyle());
    }

    /// <summary>Creates the data template that shows a document in a viewer that takes the document as its data.</summary>
    /// <param name="documentType">The type of the document.</param>
    /// <param name="viewerType">The type of the viewer.</param>
    /// <param name="document">The property of the viewer that holds the document.</param>
    /// <returns>The data template.</returns>
    private static DataTemplate CreateDocumentTemplate(Type documentType, Type viewerType, DependencyProperty document)
    {
        var viewer = new FrameworkElementFactory(viewerType);
        viewer.SetBinding(document, new Binding());
        return new(documentType) { VisualTree = viewer };
    }

    /// <summary>Creates a gradient from the text color of the inactive caption to its color.</summary>
    /// <param name="start">The start point.</param>
    /// <param name="end">The end point.</param>
    /// <param name="textOffset">The offset of the text color.</param>
    /// <param name="colorOffset">The offset of the caption color.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateToolBarGradient(string start, string end, double textOffset, double colorOffset)
    {
        var brush = new LinearGradientBrush { StartPoint = Point.Parse(start), EndPoint = Point.Parse(end) };
        brush.GradientStops.Add(new(SystemColors.InactiveCaptionTextColor, textOffset));
        brush.GradientStops.Add(new(SystemColors.InactiveCaptionColor, colorOffset));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the style of the document viewer: the tool bar host, the scroll viewer for the pages, the shadow of the tool bar and the find tool bar host.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDocumentViewerStyle()
    {
        var style = new Style(typeof(DocumentViewer));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(ContextMenuKey)));

        var grid = new FrameworkElementFactory(typeof(Grid));
        ThemeParts.TemplateBind(grid, Panel.BackgroundProperty, Control.BackgroundProperty);
        grid.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));

        // The tool bar is the style of this content control, which PresentationUI holds.
        var toolBarHost = new FrameworkElementFactory(typeof(ContentControl));
        toolBarHost.SetValue(FrameworkElement.StyleProperty, new DynamicResourceExtension(ToolBarStyleKey));
        toolBarHost.SetValue(Grid.RowProperty, FirstIndex);
        toolBarHost.SetValue(Grid.ColumnProperty, FirstIndex);
        ThemeParts.TemplateBind(toolBarHost, UIElement.FocusableProperty, UIElement.FocusableProperty);
        toolBarHost.SetValue(KeyboardNavigation.TabIndexProperty, FirstIndex);
        grid.AppendChild(toolBarHost);

        var content = new FrameworkElementFactory(typeof(ScrollViewer), ContentHostName);
        content.SetValue(Grid.RowProperty, SecondIndex);
        content.SetValue(Grid.ColumnProperty, FirstIndex);
        content.SetValue(ScrollViewer.CanContentScrollProperty, true);
        content.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        ThemeParts.TemplateBind(content, UIElement.FocusableProperty, UIElement.FocusableProperty);
        content.SetValue(Control.IsTabStopProperty, true);
        content.SetValue(KeyboardNavigation.TabIndexProperty, SecondIndex);
        grid.AppendChild(content);
        grid.AppendChild(CreateToolBarShadow());

        var findHost = new FrameworkElementFactory(typeof(ContentControl), FindToolBarHostName);
        findHost.SetValue(Grid.RowProperty, ThirdIndex);
        findHost.SetValue(Grid.ColumnProperty, FirstIndex);
        findHost.SetValue(KeyboardNavigation.TabIndexProperty, ThirdIndex);
        ThemeParts.TemplateBind(findHost, UIElement.FocusableProperty, UIElement.FocusableProperty);
        grid.AppendChild(findHost);

        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        border.SetValue(UIElement.FocusableProperty, false);
        border.AppendChild(grid);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(DocumentViewer)) { VisualTree = border }));
        return style;
    }

    /// <summary>Creates the shadow below the tool bar: a dock panel that saves the room of the vertical scroll bar and a rectangle that fades from translucent black.</summary>
    /// <returns>The factory of the dock panel.</returns>
    private static FrameworkElementFactory CreateToolBarShadow()
    {
        var shadow = new FrameworkElementFactory(typeof(DockPanel));
        shadow.SetValue(Grid.RowProperty, SecondIndex);
        var scrollBarRoom = new FrameworkElementFactory(typeof(FrameworkElement));
        scrollBarRoom.SetValue(DockPanel.DockProperty, Dock.Right);
        scrollBarRoom.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        shadow.AppendChild(scrollBarRoom);
        var rectangle = new FrameworkElementFactory(typeof(Rectangle));
        rectangle.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
        rectangle.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        rectangle.SetValue(FrameworkElement.HeightProperty, ShadowHeight);
        rectangle.SetValue(Shape.FillProperty, ThemeParts.CreateStopsGradient("0,0", "0,1", "#66000000 0; Transparent 1"));
        shadow.AppendChild(rectangle);
        return shadow;
    }

    /// <summary>
    /// Creates the style of the container of a page that shows its border: the page in a black border on a white ground, with a gap on the right and below
    /// that holds a translucent shadow.
    /// </summary>
    /// <returns>The style.</returns>
    private static Style CreatePageContainerStyle()
    {
        var style = new Style(typeof(ContentControl));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), new(PageShadowSize)));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), new(PageShadowSize)));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(PageShadowSize)));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(PageShadowSize)));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, Brushes.White);
        border.SetValue(Border.BorderBrushProperty, Brushes.Black);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(Grid.RowSpanProperty, ThirdIndex);
        border.SetValue(Grid.ColumnSpanProperty, ThirdIndex);
        border.AppendChild(new(typeof(ContentPresenter)));
        grid.AppendChild(border);
        grid.AppendChild(CreateShadow(ThirdIndex, SecondIndex, 1));
        grid.AppendChild(CreateShadow(SecondIndex, ThirdIndex, ThirdIndex));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ContentControl)) { VisualTree = grid }));
        return style;
    }

    /// <summary>Creates one rectangle of the shadow of a page.</summary>
    /// <param name="column">The column.</param>
    /// <param name="row">The row.</param>
    /// <param name="columnSpan">The number of columns.</param>
    /// <returns>The factory of the rectangle.</returns>
    private static FrameworkElementFactory CreateShadow(int column, int row, int columnSpan)
    {
        var shadow = new FrameworkElementFactory(typeof(Rectangle));
        shadow.SetValue(Shape.FillProperty, Brushes.Black);
        shadow.SetValue(UIElement.OpacityProperty, PageShadowOpacity);
        shadow.SetValue(Grid.ColumnProperty, column);
        shadow.SetValue(Grid.RowProperty, row);
        if (columnSpan > 1)
        {
            shadow.SetValue(Grid.ColumnSpanProperty, columnSpan);
        }

        return shadow;
    }

    /// <summary>Creates a row or column definition.</summary>
    /// <param name="type">The type of the definition.</param>
    /// <param name="size">The height or width.</param>
    /// <returns>The factory of the definition.</returns>
    private static FrameworkElementFactory CreateDefinition(Type type, GridLength size)
    {
        var definition = new FrameworkElementFactory(type);
        definition.SetValue(type == typeof(RowDefinition) ? RowDefinition.HeightProperty : ColumnDefinition.WidthProperty, size);
        return definition;
    }
}
