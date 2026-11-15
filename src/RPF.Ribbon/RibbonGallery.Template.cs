// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the gallery, which WPF reads from its theme dictionary.</content>
public partial class RibbonGallery
{
    /// <summary>The name of the outer border, which has the colors of the ribbon.</summary>
    private const string BorderName = "Border";

    /// <summary>The name of the border that lightens the colors of the ribbon.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the grid that holds the filter pane and the filter menu button.</summary>
    private const string FilterHostName = "FilterHost";

    /// <summary>The name of the canvas that keeps the background in place behind scrolled categories.</summary>
    private const string BackgroundCanvasName = "BackgroundCanvas";

    /// <summary>The name of the rectangle that repeats the outer border behind the categories.</summary>
    private const string OpaqueRectName = "OpaqueRect";

    /// <summary>The name of the rectangle that repeats the lightening behind the categories.</summary>
    private const string OverlayRectName = "OverlayRect";

    /// <summary>The row of the scroll viewer.</summary>
    private const int ScrollViewerRow = 1;

    /// <summary>The lightening of the colors of the ribbon.</summary>
    private static readonly Brush InnerBorderBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF));

    /// <summary>The border of the gallery: above and below.</summary>
    private static readonly Thickness DefaultBorderThickness = new(0, 1, 0, 1);

    /// <summary>Creates the default style: the colors of the gallery come from the ribbon, and the categories are stacked by the panel of the categories.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonGallery));
        style.Setters.Add(new Setter(BorderBrushProperty, TemplateTree.RibbonValue(Ribbon.BorderBrushProperty)));
        style.Setters.Add(new Setter(BackgroundProperty, TemplateTree.RibbonValue(Ribbon.BackgroundProperty)));
        style.Setters.Add(new Setter(BorderThicknessProperty, DefaultBorderThickness));
        style.Setters.Add(new Setter(FocusableProperty, false));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled));
        style.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Visible));
        style.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(CommandParameterProperty, TemplateTree.SelfBinding(SelectedItemProperty)));
        style.Setters.Add(new Setter(PreviewCommandParameterProperty, TemplateTree.SelfBinding(HighlightedItemProperty)));
        var itemsPanel = new ItemsPanelTemplate { StandaloneFactory = static () => new Primitives.RibbonGalleryCategoriesPanel() };
        itemsPanel.Seal();
        style.Setters.Add(new Setter(ItemsPanelProperty, itemsPanel));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template with the triggers for scrolling, filtering, the disabled state and the high contrast colors.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonGallery)) { Factory = CreateTemplateTree };

        // The background stays in place while the categories are scrolled by pixels.
        var scrolling = new Trigger { SourceName = ScrollViewerTemplatePartName, Property = ScrollViewer.CanContentScrollProperty, Value = false };
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), OverlayRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), OverlayRectName));
        template.Triggers.Add(scrolling);
        template.Triggers.Add(TemplateTree.CreateTrigger(IsEnabledProperty, false, new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey), BorderName)));
        template.Triggers.Add(TemplateTree.CreateTrigger(CanUserFilterProperty, false, new Setter(VisibilityProperty, Visibility.Collapsed, FilterHostName)));

        // Without a filter pane of its own, the gallery filters with the menu button.
        var withoutPane = new MultiTrigger();
        withoutPane.Conditions.Add(new(FilterPaneContentProperty, null));
        withoutPane.Conditions.Add(new(FilterPaneContentTemplateProperty, null));
        withoutPane.Setters.Add(new Setter(VisibilityProperty, Visibility.Visible, FilterMenuButtonTemplatePartName));
        withoutPane.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed, FilterContentPaneTemplatePartName));
        template.Triggers.Add(withoutPane);
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, BorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), BorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName)));
        return template;
    }

    /// <summary>Creates a binding to a scroll offset of the scroll viewer around the categories.</summary>
    /// <param name="offsetProperty">The offset property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateScrollOffsetBinding(DependencyProperty offsetProperty) => new() { ElementName = ScrollViewerTemplatePartName, Path = new(offsetProperty) };

    /// <summary>Builds the tree of the default template: the filter above the scroll viewer with the categories, in two borders.</summary>
    /// <param name="owner">The gallery.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var border = new Border { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(border);
        _ = TemplateTree.Named(names, BorderName, border);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(border, Border.BorderThicknessProperty, owner, BorderThicknessProperty);

        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border());
        innerBorder.SetTemplateValue(Border.BackgroundProperty, InnerBorderBackground);
        border.Child = innerBorder;

        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        _ = grid.Children.Add(CreateFilterHost(owner, names));
        var scrollViewer = TemplateTree.Named(names, ScrollViewerTemplatePartName, new ScrollViewer { Focusable = false });
        Grid.SetRow(scrollViewer, ScrollViewerRow);
        TemplateTree.Bind(scrollViewer, PaddingProperty, owner, PaddingProperty);
        scrollViewer.Content = CreateScrollContent(owner, names, border);
        _ = grid.Children.Add(scrollViewer);
        innerBorder.Child = grid;
        return border;
    }

    /// <summary>Builds the filter pane and the filter menu button, which share a place.</summary>
    /// <param name="owner">The gallery.</param>
    /// <param name="names">The names of the template.</param>
    /// <returns>The grid that holds them.</returns>
    private static Grid CreateFilterHost(Control owner, NameScope names)
    {
        var filterHost = TemplateTree.Named(names, FilterHostName, new Grid());
        var pane = TemplateTree.Named(names, FilterContentPaneTemplatePartName, new ContentPresenter());
        TemplateTree.Bind(pane, ContentControl.ContentProperty, owner, FilterPaneContentProperty);
        TemplateTree.Bind(pane, ContentControl.ContentTemplateProperty, owner, FilterPaneContentTemplateProperty);
        _ = filterHost.Children.Add(pane);
        var button = TemplateTree.Named(names, FilterMenuButtonTemplatePartName, new RibbonFilterMenuButton { HorizontalContentAlignment = HorizontalAlignment.Left });
        button.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        TemplateTree.Bind(button, StyleProperty, owner, FilterMenuButtonStyleProperty);
        TemplateTree.Bind(button, ItemContainerStyleSelectorProperty, owner, FilterItemContainerStyleSelectorProperty);
        TemplateTree.Bind(button, ItemTemplateSelectorProperty, owner, FilterItemTemplateSelectorProperty);
        _ = filterHost.Children.Add(button);
        return filterHost;
    }

    /// <summary>Builds the content of the scroll viewer: the background that stays in place, and the categories.</summary>
    /// <param name="owner">The gallery.</param>
    /// <param name="names">The names of the template.</param>
    /// <param name="border">The outer border, whose size the background has.</param>
    /// <returns>The grid that holds them.</returns>
    private static Grid CreateScrollContent(Control owner, NameScope names, Border border)
    {
        var grid = new Grid();
        RenderOptions.SetClearTypeHint(grid, ClearTypeHint.Enabled);
        var canvas = TemplateTree.Named(names, BackgroundCanvasName, new Canvas
        {
            Height = 0,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        });
        var opaque = CreateBackgroundRectangle(names, OpaqueRectName, border);
        TemplateTree.Bind(opaque, Shape.FillProperty, border, Border.BackgroundProperty);
        _ = canvas.Children.Add(opaque);
        var overlay = CreateBackgroundRectangle(names, OverlayRectName, border);
        overlay.SetTemplateValue(Shape.FillProperty, InnerBorderBackground);
        _ = canvas.Children.Add(overlay);
        _ = grid.Children.Add(canvas);
        var presenter = TemplateTree.Named(names, ItemsHostName, new ItemsPresenter());
        KeyboardNavigation.SetDirectionalNavigation(presenter, KeyboardNavigationMode.Continue);
        TemplateTree.Bind(presenter, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        _ = grid.Children.Add(presenter);
        return grid;
    }

    /// <summary>Builds a rectangle with the size of a border.</summary>
    /// <param name="names">The names of the template.</param>
    /// <param name="name">The name of the rectangle.</param>
    /// <param name="border">The border.</param>
    /// <returns>The rectangle.</returns>
    private static Rectangle CreateBackgroundRectangle(NameScope names, string name, Border border)
    {
        var rectangle = TemplateTree.Named(names, name, new Rectangle());
        TemplateTree.Bind(rectangle, HeightProperty, border, ActualHeightProperty);
        TemplateTree.Bind(rectangle, WidthProperty, border, ActualWidthProperty);
        return rectangle;
    }
}
