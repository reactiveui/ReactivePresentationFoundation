// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace System.Windows.Controls;

/// <content>The parts of the tool bars that both viewers share: the page buttons, the page count and the zoom controls.</content>
internal static partial class PresentationUIResources
{
    /// <summary>The up arrow of the button to the previous page.</summary>
    private const string UpArrow = "M 5,0 L 5,10 L 0,5 Z";

    /// <summary>The down arrow of the button to the next page.</summary>
    private const string DownArrow = "M 0,0 L 0,10 L 5,5 Z";

    /// <summary>Gets the key of the context menu of the viewers.</summary>
    private static ComponentResourceKey ContextMenuKey { get; } = Key(ContextMenuId);

    /// <summary>Creates a definition of a row or column of a grid.</summary>
    /// <param name="type">The type of the definition.</param>
    /// <param name="size">The height or width.</param>
    /// <returns>The factory of the definition.</returns>
    private static FrameworkElementFactory CreateDefinition(Type type, GridLength size)
    {
        var definition = new FrameworkElementFactory(type);
        definition.SetValue(type == typeof(RowDefinition) ? RowDefinition.HeightProperty : ColumnDefinition.WidthProperty, size);
        return definition;
    }

    /// <summary>Creates the style setters and triggers that both viewer types share: the context menu and the inactive selection brush.</summary>
    /// <param name="style">The style.</param>
    /// <param name="properties">The properties of the viewer type.</param>
    private static void AddViewerSetters(Style style, ViewerProperties properties)
    {
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(ContextMenuKey)));
        var inactive = new MultiTrigger();
        inactive.Conditions.Add(new(properties.IsInactiveSelectionHighlightEnabled, true));
        inactive.Conditions.Add(new(properties.IsSelectionActive, false));
        inactive.Setters.Add(new Setter(properties.SelectionBrush, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        style.Triggers.Add(inactive);
    }

    /// <summary>Creates the arrow button that goes to the previous or the next page.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <param name="next">Whether the button goes to the next page.</param>
    /// <param name="properties">The properties of the viewer type.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreatePageButton(ToolBarParts parts, bool next, ViewerProperties properties)
    {
        var arrow = new FrameworkElementFactory(typeof(ShapePath));
        Bind(arrow, ShapePath.FillProperty, Control.ForegroundProperty);
        arrow.SetValue(ShapePath.DataProperty, CreateGeometry(next ? DownArrow : UpArrow));
        var viewbox = new FrameworkElementFactory(typeof(Viewbox));
        Bind(viewbox, FrameworkElement.HeightProperty, Control.FontSizeProperty);
        viewbox.AppendChild(arrow);
        var button = new FrameworkElementFactory(typeof(RepeatButton));
        button.SetValue(FrameworkElement.StyleProperty, parts.Repeat);
        button.SetValue(FrameworkElement.ToolTipProperty, next ? "Next Page" : "Previous Page");
        button.SetValue(ButtonBase.CommandProperty, next ? NavigationCommands.NextPage : NavigationCommands.PreviousPage);
        Bind(button, UIElement.IsEnabledProperty, next ? properties.CanGoToNextPage : properties.CanGoToPreviousPage);
        button.SetValue(UIElement.FocusableProperty, false);
        button.AppendChild(viewbox);
        return button;
    }

    /// <summary>Creates a text block that shows a property of the viewer.</summary>
    /// <param name="property">The property to show.</param>
    /// <returns>The factory of the text block.</returns>
    private static FrameworkElementFactory CreateValueText(DependencyProperty property)
    {
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetValue(TextBlock.TextProperty, ParentBinding(property));
        return text;
    }

    /// <summary>Creates a text block of a fixed text; the pieces of the page count sit in a stack panel, as a nested text block loses its templated parent.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The factory of the text block.</returns>
    private static FrameworkElementFactory CreateText(string text)
    {
        var block = new FrameworkElementFactory(typeof(TextBlock));
        block.SetValue(TextBlock.TextProperty, text);
        return block;
    }

    /// <summary>Creates the page count and the buttons to the previous and the next page.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <param name="properties">The properties of the viewer type.</param>
    /// <param name="name">The name of the panel, or null.</param>
    /// <returns>The factory of the panel.</returns>
    private static FrameworkElementFactory CreatePageNavigation(ToolBarParts parts, ViewerProperties properties, string? name)
    {
        var count = new FrameworkElementFactory(typeof(StackPanel));
        count.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        count.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        count.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        count.AppendChild(CreateText(" "));
        count.AppendChild(CreateValueText(properties.PageNumber));
        count.AppendChild(CreateText(" of "));
        count.AppendChild(CreateValueText(properties.PageCount));
        count.AppendChild(CreateText(" "));
        var panel = new FrameworkElementFactory(typeof(StackPanel), name);
        panel.SetValue(Grid.ColumnProperty, Second);
        panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        panel.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        panel.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        panel.AppendChild(CreatePageButton(parts, false, properties));
        panel.AppendChild(count);
        panel.AppendChild(CreatePageButton(parts, true, properties));
        return panel;
    }

    /// <summary>Creates a button that decreases or increases the zoom.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <param name="zoomIn">Whether the button increases the zoom.</param>
    /// <param name="column">The column of the button.</param>
    /// <param name="properties">The properties of the viewer type.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateZoomButton(ToolBarParts parts, bool zoomIn, int column, ViewerProperties properties)
    {
        var button = new FrameworkElementFactory(typeof(RepeatButton));
        button.SetValue(Grid.ColumnProperty, column);
        button.SetValue(ButtonBase.CommandProperty, zoomIn ? NavigationCommands.IncreaseZoom : NavigationCommands.DecreaseZoom);
        button.SetValue(FrameworkElement.ToolTipProperty, zoomIn ? "Increase Zoom" : "Decrease Zoom");
        button.SetValue(FrameworkElement.StyleProperty, zoomIn ? parts.ZoomIn : parts.ZoomOut);
        Bind(button, UIElement.IsEnabledProperty, zoomIn ? properties.CanIncreaseZoom : properties.CanDecreaseZoom);
        Bind(button, Control.ForegroundProperty, Control.ForegroundProperty);
        Bind(button, Control.BorderBrushProperty, Control.BorderBrushProperty);
        Bind(button, FrameworkElement.WidthProperty, Control.FontSizeProperty);
        Bind(button, FrameworkElement.HeightProperty, Control.FontSizeProperty);
        button.SetValue(UIElement.FocusableProperty, false);
        button.SetValue(FrameworkElement.LayoutTransformProperty, new ScaleTransform(ZoomButtonScale, ZoomButtonScale));
        return button;
    }

    /// <summary>Creates the slider that sets the zoom.</summary>
    /// <param name="parts">The styles of the tool bar.</param>
    /// <param name="column">The column of the slider.</param>
    /// <param name="properties">The properties of the viewer type.</param>
    /// <returns>The factory of the slider.</returns>
    private static FrameworkElementFactory CreateZoomSlider(ToolBarParts parts, int column, ViewerProperties properties)
    {
        var slider = new FrameworkElementFactory(typeof(Slider));
        slider.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        slider.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        slider.SetValue(Grid.ColumnProperty, column);
        slider.SetValue(FrameworkElement.WidthProperty, SliderWidth);
        slider.SetValue(UIElement.FocusableProperty, false);
        slider.SetValue(RangeBase.ValueProperty, ParentBinding(properties.Zoom, Data.BindingMode.TwoWay));
        Bind(slider, RangeBase.MinimumProperty, properties.MinZoom);
        Bind(slider, RangeBase.MaximumProperty, properties.MaxZoom);
        Bind(slider, RangeBase.LargeChangeProperty, properties.ZoomIncrement);
        Bind(slider, RangeBase.SmallChangeProperty, properties.ZoomIncrement);
        Bind(slider, Slider.TickFrequencyProperty, properties.ZoomIncrement);
        Bind(slider, Control.FontSizeProperty, Control.FontSizeProperty);
        slider.SetValue(FrameworkElement.StyleProperty, parts.Slider);
        return slider;
    }

    /// <summary>The properties of a viewer type that its tool bar and style bind to.</summary>
    /// <param name="Zoom">The zoom.</param>
    /// <param name="MinZoom">The smallest zoom.</param>
    /// <param name="MaxZoom">The largest zoom.</param>
    /// <param name="ZoomIncrement">The size of a zoom step.</param>
    /// <param name="CanIncreaseZoom">Whether the zoom can increase.</param>
    /// <param name="CanDecreaseZoom">Whether the zoom can decrease.</param>
    /// <param name="CanGoToNextPage">Whether a next page exists.</param>
    /// <param name="CanGoToPreviousPage">Whether a previous page exists.</param>
    /// <param name="PageNumber">The number of the shown page.</param>
    /// <param name="PageCount">The number of pages.</param>
    /// <param name="IsInactiveSelectionHighlightEnabled">Whether an inactive selection stays highlighted.</param>
    /// <param name="IsSelectionActive">Whether the selection is active.</param>
    /// <param name="SelectionBrush">The brush of the selection.</param>
    private sealed record ViewerProperties(
        DependencyProperty Zoom,
        DependencyProperty MinZoom,
        DependencyProperty MaxZoom,
        DependencyProperty ZoomIncrement,
        DependencyProperty CanIncreaseZoom,
        DependencyProperty CanDecreaseZoom,
        DependencyProperty CanGoToNextPage,
        DependencyProperty CanGoToPreviousPage,
        DependencyProperty PageNumber,
        DependencyProperty PageCount,
        DependencyProperty IsInactiveSelectionHighlightEnabled,
        DependencyProperty IsSelectionActive,
        DependencyProperty SelectionBrush);
}
