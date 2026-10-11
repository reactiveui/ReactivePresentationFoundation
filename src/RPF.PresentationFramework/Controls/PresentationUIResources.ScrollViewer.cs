// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;

namespace System.Windows.Controls;

/// <content>The styles of the flow document scroll viewer: the viewer with its tool bar, and the scroll view that the reader shows.</content>
internal static partial class PresentationUIResources
{
    /// <summary>The identifier of the style of the flow document scroll viewer.</summary>
    internal const string ScrollViewerStyleId = "PUIFlowDocumentScrollViewer";

    /// <summary>The identifier of the style of the scroll viewer that the reader shows in scroll mode.</summary>
    internal const string ScrollViewStyleId = "PUIScrollViewStyleKey";

    /// <summary>The name of the host of the tool bar.</summary>
    internal const string ToolBarHostName = "PART_ToolBarHost";

    /// <summary>Gets the properties of the flow document scroll viewer that its tool bar binds to; it has no pages, so the page properties are placeholders.</summary>
    private static ViewerProperties ScrollViewerProperties { get; } = new(
        FlowDocumentScrollViewer.ZoomProperty,
        FlowDocumentScrollViewer.MinZoomProperty,
        FlowDocumentScrollViewer.MaxZoomProperty,
        FlowDocumentScrollViewer.ZoomIncrementProperty,
        FlowDocumentScrollViewer.CanIncreaseZoomProperty,
        FlowDocumentScrollViewer.CanDecreaseZoomProperty,
        DocumentViewerBase.CanGoToNextPageProperty,
        DocumentViewerBase.CanGoToPreviousPageProperty,
        DocumentViewerBase.MasterPageNumberProperty,
        DocumentViewerBase.PageCountProperty,
        FlowDocumentScrollViewer.IsInactiveSelectionHighlightEnabledProperty,
        FlowDocumentScrollViewer.IsSelectionActiveProperty,
        FlowDocumentScrollViewer.SelectionBrushProperty);

    /// <summary>Creates the style of the flow document scroll viewer: the scrolling content, and below it the tool bar with the find host and the zoom controls.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <returns>The style.</returns>
    private static Style CreateScrollViewerStyle(ToolBarParts parts)
    {
        var properties = ScrollViewerProperties;
        var zoom = new FrameworkElementFactory(typeof(Grid));
        zoom.SetValue(Grid.ColumnProperty, Second);
        zoom.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        zoom.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        zoom.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        zoom.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        zoom.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        zoom.AppendChild(CreateZoomButton(parts, false, 0, properties));
        zoom.AppendChild(CreateZoomSlider(parts, Second, properties));
        zoom.AppendChild(CreateZoomButton(parts, true, Third, properties));
        var bar = new FrameworkElementFactory(typeof(Grid));
        bar.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        bar.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        bar.AppendChild(CreateFindHost(0));
        bar.AppendChild(zoom);
        var toolBar = new FrameworkElementFactory(typeof(Border), ToolBarHostName);
        toolBar.SetValue(Grid.RowProperty, Second);
        Bind(toolBar, Border.BackgroundProperty, Control.BackgroundProperty);
        toolBar.AppendChild(bar);

        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(FrameworkElement.LanguageProperty, XmlLanguage.GetLanguage(ToolBarLanguage));
        root.AppendChild(CreateDefinition(typeof(RowDefinition), new(1, GridUnitType.Star)));
        root.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        root.AppendChild(CreateScrollContent(false));
        root.AppendChild(toolBar);
        return CreateScrollStyle(root, properties);
    }

    /// <summary>Creates the style of the scroll viewer that the reader shows in scroll mode: the scrolling content alone.</summary>
    /// <returns>The style.</returns>
    private static Style CreateScrollViewStyle() => CreateScrollStyle(CreateScrollContent(true), ScrollViewerProperties);

    /// <summary>Creates a style of the flow document scroll viewer around the root of a template.</summary>
    /// <param name="root">The root of the template.</param>
    /// <param name="properties">The properties of the viewer.</param>
    /// <returns>The style.</returns>
    private static Style CreateScrollStyle(FrameworkElementFactory root, ViewerProperties properties)
    {
        var style = new Style(typeof(FlowDocumentScrollViewer));
        AddViewerSetters(style, properties);
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        style.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local));
        style.Setters.Add(new Setter(Control.TemplateProperty, Seal(new ControlTemplate(typeof(FlowDocumentScrollViewer)) { VisualTree = root })));
        return Seal(style);
    }

    /// <summary>Creates the border and the scroll viewer that holds the document.</summary>
    /// <param name="horizontalBar">Whether the scroll viewer shows its horizontal scroll bar as needed.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateScrollContent(bool horizontalBar)
    {
        var host = new FrameworkElementFactory(typeof(ScrollViewer), ContentHostName);
        if (horizontalBar)
        {
            host.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        }

        Bind(host, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        Bind(host, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        host.SetValue(ScrollViewer.CanContentScrollProperty, true);
        var border = new FrameworkElementFactory(typeof(Border));
        Bind(border, FrameworkElement.MarginProperty, Control.PaddingProperty);
        Bind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        Bind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        border.AppendChild(host);
        return border;
    }
}
