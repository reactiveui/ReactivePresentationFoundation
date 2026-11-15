// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using ArrowPath = System.Windows.Shapes.Path;

namespace System.Windows.Controls;

/// <summary>
/// Builds the style a menu gives the scroll viewer around its items, which WPF reads from its theme dictionary: no scroll bars, but a
/// button above and below the items that scrolls a line while the mouse is over it, shown only while there is something to scroll to.
/// </summary>
internal static class MenuScrollViewerStyle
{
    /// <summary>The share of the scrolled range at which the upper button is hidden: the top.</summary>
    private const double TopPercent = 0;

    /// <summary>The share of the scrolled range at which the lower button is hidden: the bottom.</summary>
    private const double BottomPercent = 100;

    /// <summary>The margin around the arrow of a scroll button.</summary>
    private const double ArrowMargin = 6;

    /// <summary>The row of the items.</summary>
    private const int ContentRow = 1;

    /// <summary>The row of the lower scroll button.</summary>
    private const int LowerRow = 2;

    /// <summary>The arrow of the upper scroll button.</summary>
    private const string UpArrowData = "M 0,4 L 3.5,0 L 7,4 Z";

    /// <summary>The arrow of the lower scroll button.</summary>
    private const string DownArrowData = "M 0,0 L 3.5,4 L 7,0 Z";

    /// <summary>Gets the key of the style.</summary>
    internal static ComponentResourceKey Key { get; } = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>Creates the style, sealed so that every thread can use it.</summary>
    /// <returns>The style.</returns>
    internal static Style Create()
    {
        var template = new ControlTemplate(typeof(ScrollViewer)) { Factory = CreateTree };
        template.Seal();
        var style = new Style(typeof(ScrollViewer));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Builds the tree of the template: the items between the two scroll buttons.</summary>
    /// <param name="owner">The scroll viewer.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTree(Control owner)
    {
        var grid = new Grid { SnapsToDevicePixels = true };
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });

        var presenter = new ScrollContentPresenter();
        Bind(presenter, ContentPresenter.ContentProperty, owner, ContentControl.ContentProperty);
        Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, ContentControl.ContentTemplateProperty);
        Bind(presenter, FrameworkElement.MarginProperty, owner, Control.PaddingProperty);
        Bind(presenter, ScrollContentPresenter.CanContentScrollProperty, owner, ScrollViewer.CanContentScrollProperty);
        var border = new Border { Child = presenter };
        Grid.SetRow(border, ContentRow);

        var down = CreateScrollButton(owner, ScrollBar.LineDownCommand, DownArrowData, BottomPercent);
        Grid.SetRow(down, LowerRow);
        _ = grid.Children.Add(border);
        _ = grid.Children.Add(CreateScrollButton(owner, ScrollBar.LineUpCommand, UpArrowData, TopPercent));
        _ = grid.Children.Add(down);
        return grid;
    }

    /// <summary>Builds a button that scrolls the viewer a line while the mouse is over it, hidden at the end it scrolls to.</summary>
    /// <param name="owner">The scroll viewer.</param>
    /// <param name="command">The command that scrolls a line.</param>
    /// <param name="arrowData">The geometry of the arrow.</param>
    /// <param name="hiddenAtPercent">The share of the scrolled range at which the button is hidden.</param>
    /// <returns>The button.</returns>
    private static RepeatButton CreateScrollButton(Control owner, RoutedCommand command, string arrowData, double hiddenAtPercent)
    {
        var arrow = Geometry.Parse(arrowData);
        arrow.Freeze();
        var button = new RepeatButton
        {
            ClickMode = ClickMode.Hover,
            Focusable = false,
            Command = command,
            CommandTarget = owner,
            Template = new(typeof(RepeatButton)) { Factory = CreateButtonTree },
            Content = new ArrowPath { Data = arrow, Fill = RPF.Presentation.FrozenBrushes.Create(Color.FromRgb(0x21, 0x21, 0x21)) },
        };
        var visibility = new MultiBinding { Converter = new MenuScrollingVisibilityConverter(), ConverterParameter = hiddenAtPercent, FallbackValue = Visibility.Collapsed };
        visibility.Bindings.Add(CreateBinding(owner, ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
        visibility.Bindings.Add(CreateBinding(owner, ScrollViewer.VerticalOffsetProperty));
        visibility.Bindings.Add(CreateBinding(owner, ScrollViewer.ExtentHeightProperty));
        visibility.Bindings.Add(CreateBinding(owner, ScrollViewer.ViewportHeightProperty));
        _ = button.SetTemplateBinding(UIElement.VisibilityProperty, visibility);
        return button;
    }

    /// <summary>Builds the tree of a scroll button: its arrow in the middle of a transparent border.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateButtonTree(Control owner)
    {
        var presenter = new ContentPresenter { Margin = new(ArrowMargin), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        Bind(presenter, ContentPresenter.ContentProperty, owner, ContentControl.ContentProperty);
        return new() { SnapsToDevicePixels = true, Background = Brushes.Transparent, BorderBrush = Brushes.Transparent, BorderThickness = new(1), Child = presenter };
    }

    /// <summary>Binds a property of a part of a template to a property of the templated control.</summary>
    /// <param name="target">The part.</param>
    /// <param name="targetProperty">The property of the part.</param>
    /// <param name="owner">The templated control.</param>
    /// <param name="sourceProperty">The property of the control.</param>
    private static void Bind(FrameworkElement target, DependencyProperty targetProperty, Control owner, DependencyProperty sourceProperty) =>
        _ = target.SetTemplateBinding(targetProperty, CreateBinding(owner, sourceProperty));

    /// <summary>Creates a one-way binding to a property of the templated control.</summary>
    /// <param name="owner">The templated control.</param>
    /// <param name="sourceProperty">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateBinding(Control owner, DependencyProperty sourceProperty) => new() { Source = owner, Path = new(sourceProperty), Mode = BindingMode.OneWay };
}
