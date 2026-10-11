// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the tab, which WPF reads from its theme dictionary.</content>
public partial class RibbonTab
{
    /// <summary>The name of the grid that is the root of the template.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the line left of the header of the tab.</summary>
    private const string OuterLeftLineName = "OuterLeftLine";

    /// <summary>The name of the line right of the header of the tab.</summary>
    private const string OuterRightLineName = "OuterRightLine";

    /// <summary>The name of the scroll viewer around the groups.</summary>
    private const string ScrollViewerName = "ScrollViewer";

    /// <summary>The name of the canvas that keeps the background in place behind scrolled groups.</summary>
    private const string BackgroundCanvasName = "BackgroundCanvas";

    /// <summary>The name of the rectangle that repeats the background of the ribbon.</summary>
    private const string OpaqueRectName = "OpaqueRect";

    /// <summary>The name of the rectangle that lightens the background.</summary>
    private const string OverlayRectName = "OverlayRect";

    /// <summary>The name of the rectangle that lightens the background once more.</summary>
    private const string InnerOverlayRectName = "InnerOverlayRect";

    /// <summary>The name of the presenter of the groups.</summary>
    private const string ItemsPresenterName = "ItemsPresenter";

    /// <summary>The thickness of the lines beside the header of the tab.</summary>
    private const double LineThickness = 2;

    /// <summary>The middle of the overlay gradient.</summary>
    private const double GradientCenter = 0.5;

    /// <summary>The offset of the second stop of the overlay gradient.</summary>
    private const double GradientNearTop = 0.1;

    /// <summary>The brush of the rectangle that lightens the background.</summary>
    private static readonly LinearGradientBrush OverlayBrush = CreateOverlayBrush();

    /// <summary>The brush of the rectangle that lightens the background once more.</summary>
    private static readonly Brush InnerOverlayBrush = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x60, 0xFF, 0xFF, 0xFF));

    /// <summary>The converter that shows the tab while it is selected.</summary>
    private static readonly BooleanToVisibilityConverter SelectedToVisibility = new();

    /// <summary>The margin of the canvas that keeps the background in place.</summary>
    private static readonly Thickness BackgroundCanvasMargin = new(0, 1, 0, 0);

    /// <summary>Creates the default style: the tab is a key tip scope, and its template shows the groups while the tab is selected.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonTab));
        style.Setters.Add(new Setter(KeyTipService.IsKeyTipScopeProperty, true));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template with the triggers for scrolling and high contrast.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonTab)) { Factory = CreateTemplateTree };

        // The background stays in place while the groups are scrolled by pixels.
        var scrolling = new Trigger { SourceName = ScrollViewerName, Property = ScrollViewer.CanContentScrollProperty, Value = false };
        foreach (var name in new[] { OpaqueRectName, OverlayRectName, InnerOverlayRectName })
        {
            scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), name));
            scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), name));
        }

        template.Triggers.Add(scrolling);

        // Without a contextual tab group the lines beside the header have the border color of the ribbon.
        template.Triggers.Add(CreateWithoutGroupTrigger());
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), OuterLeftLineName),
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), OuterRightLineName)));
        return template;
    }

    /// <summary>Creates the trigger that gives the lines beside the header the border color of the ribbon while the tab has no contextual tab group.</summary>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateWithoutGroupTrigger()
    {
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new() { Binding = SystemParametersProxy.CreateHighContrastBinding(), Value = false });
        trigger.Conditions.Add(new() { Binding = TemplateTree.SelfBinding(ContextualTabGroupProperty), Value = null });
        trigger.Setters.Add(new Setter(Shape.StrokeProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, BorderBrushProperty), OuterLeftLineName));
        trigger.Setters.Add(new Setter(Shape.StrokeProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, BorderBrushProperty), OuterRightLineName));
        return trigger;
    }

    /// <summary>Creates a binding to a scroll offset of the scroll viewer around the groups.</summary>
    /// <param name="offsetProperty">The offset property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateScrollOffsetBinding(DependencyProperty offsetProperty) => new() { ElementName = ScrollViewerName, Path = new(offsetProperty) };

    /// <summary>Creates the brush that lightens the upper part of the background.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateOverlayBrush()
    {
        var brush = new LinearGradientBrush { StartPoint = new(GradientCenter, 0), EndPoint = new(GradientCenter, 1) };
        brush.GradientStops.Add(new(Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0xBB, 0xFF, 0xFF, 0xFF), GradientNearTop));
        brush.GradientStops.Add(new(Color.FromArgb(0x05, 0xFF, 0xFF, 0xFF), GradientCenter));
        brush.GradientStops.Add(new(Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Builds the tree of the default template: two lines beside the header, and the groups in a scroll viewer over their background.</summary>
    /// <param name="owner">The tab.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var mainGrid = new Grid { ClipToBounds = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);
        _ = mainGrid.SetTemplateBinding(VisibilityProperty, new Binding { Source = owner, Path = new(IsSelectedProperty), Converter = SelectedToVisibility, Mode = BindingMode.OneWay });
        _ = mainGrid.Children.Add(CreateLine(names, owner, OuterLeftLineName, null, TabHeaderLeftProperty));
        _ = mainGrid.Children.Add(CreateLine(names, owner, OuterRightLineName, TabHeaderRightProperty, ActualWidthProperty));

        var scrollViewer = TemplateTree.Named(names, ScrollViewerName, new ScrollViewer());
        scrollViewer.SetTemplateValue(StyleProperty, RibbonScrollViewerStyle.Style);
        _ = mainGrid.Children.Add(scrollViewer);
        var content = new Grid();
        RenderOptions.SetClearTypeHint(content, ClearTypeHint.Enabled);
        _ = content.Children.Add(CreateBackgroundCanvas(names, scrollViewer));
        _ = content.Children.Add(TemplateTree.Named(names, ItemsPresenterName, new ItemsPresenter()));
        scrollViewer.Content = content;
        return mainGrid;
    }

    /// <summary>Builds one of the lines beside the header of the tab.</summary>
    /// <param name="names">The names of the template.</param>
    /// <param name="owner">The tab.</param>
    /// <param name="name">The name of the line.</param>
    /// <param name="startProperty">The property of the tab the line starts at; null for the left edge.</param>
    /// <param name="endProperty">The property of the tab the line ends at.</param>
    /// <returns>The line.</returns>
    private static Line CreateLine(NameScope names, Control owner, string name, DependencyProperty startProperty, DependencyProperty endProperty)
    {
        var line = TemplateTree.Named(names, name, new Line { StrokeThickness = LineThickness });
        _ = line.SetTemplateBinding(Shape.StrokeProperty, TemplateTree.TemplatedParentBinding(ContextualTabGroupProperty, BackgroundProperty));
        if (startProperty is not null)
        {
            TemplateTree.Bind(line, Line.X1Property, owner, startProperty);
        }

        TemplateTree.Bind(line, Line.X2Property, owner, endProperty);
        return line;
    }

    /// <summary>Builds the canvas that repeats the background of the ribbon behind the groups, so the background does not scroll with them.</summary>
    /// <param name="names">The names of the template.</param>
    /// <param name="scrollViewer">The scroll viewer around the groups.</param>
    /// <returns>The canvas.</returns>
    private static Canvas CreateBackgroundCanvas(NameScope names, ScrollViewer scrollViewer)
    {
        var canvas = TemplateTree.Named(names, BackgroundCanvasName, new Canvas
        {
            Height = 0,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = BackgroundCanvasMargin,
        });
        var opaque = CreateBackgroundRectangle(names, scrollViewer, OpaqueRectName, null);
        _ = opaque.SetTemplateBinding(Shape.FillProperty, TemplateTree.RibbonValue(BackgroundProperty));
        _ = canvas.Children.Add(opaque);
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, scrollViewer, OverlayRectName, OverlayBrush));
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, scrollViewer, InnerOverlayRectName, InnerOverlayBrush));
        return canvas;
    }

    /// <summary>Builds a rectangle with the size of the scroll viewer.</summary>
    /// <param name="names">The names of the template.</param>
    /// <param name="scrollViewer">The scroll viewer.</param>
    /// <param name="name">The name of the rectangle.</param>
    /// <param name="fill">The fill; null when the caller binds it.</param>
    /// <returns>The rectangle.</returns>
    private static Rectangle CreateBackgroundRectangle(NameScope names, ScrollViewer scrollViewer, string name, Brush fill)
    {
        var rectangle = TemplateTree.Named(names, name, new Rectangle());
        TemplateTree.Bind(rectangle, HeightProperty, scrollViewer, ActualHeightProperty);
        TemplateTree.Bind(rectangle, WidthProperty, scrollViewer, ActualWidthProperty);
        if (fill is not null)
        {
            rectangle.Fill = fill;
        }

        return rectangle;
    }
}
