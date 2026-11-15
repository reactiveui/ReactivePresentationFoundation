// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ArrowPath = System.Windows.Shapes.Path;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// Builds the style the ribbon gives the scroll viewers of its tab headers and of the groups of a tab, which WPF reads from its theme dictionary: it
/// scrolls horizontally, without scroll bars, with a button at each end that scrolls a line and is shown only while there is something to scroll to.
/// </summary>
internal static class RibbonScrollViewerStyle
{
    /// <summary>The scroll position in percent at which the button at the left end is hidden.</summary>
    private const double LeftEndPercent = 0;

    /// <summary>The scroll position in percent at which the button at the right end is hidden.</summary>
    private const double RightEndPercent = 100;

    /// <summary>The width of a scroll button.</summary>
    private const double ButtonWidth = 14;

    /// <summary>The column of the button at the right end.</summary>
    private const int RightColumn = 2;

    /// <summary>The number of columns the content spans.</summary>
    private const int ColumnCount = 3;

    /// <summary>The name of the outer border of a scroll button.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the inner border of a scroll button.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the arrow of a scroll button.</summary>
    private const string GlyphName = "GlyphPath";

    /// <summary>The arrow of the button at the left end.</summary>
    private const string LeftGlyphData = "M 4,0 L 0,3.5 L 4,7";

    /// <summary>The arrow of the button at the right end.</summary>
    private const string RightGlyphData = "M 0,0 L 4,3.5 L 0,7";

    /// <summary>The radius of the corners of the button at the left end.</summary>
    private static readonly CornerRadius LeftCorners = new(3, 0, 0, 3);

    /// <summary>The radius of the corners of the button at the right end.</summary>
    private static readonly CornerRadius RightCorners = new(0, 3, 3, 0);

    /// <summary>The background of the inner border of a scroll button.</summary>
    private static readonly Brush InnerBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));

    /// <summary>The color of the arrow of a scroll button.</summary>
    private static readonly Brush GlyphFill = TemplateTree.CreateFrozenBrush(Color.FromRgb(0x80, 0x80, 0x80));

    /// <summary>The geometry of the arrow of the button at the left end.</summary>
    private static readonly Geometry LeftGlyph = CreateGeometry(LeftGlyphData);

    /// <summary>The geometry of the arrow of the button at the right end.</summary>
    private static readonly Geometry RightGlyph = CreateGeometry(RightGlyphData);

    /// <summary>The style of the scroll buttons.</summary>
    private static readonly Style ButtonStyle = CreateButtonStyle();

    /// <summary>The converter that decides when a scroll button is shown.</summary>
    private static readonly RibbonScrollButtonVisibilityConverter VisibilityConverter = new();

    /// <summary>Gets the style, sealed so that every thread can use it.</summary>
    internal static Style Style { get; } = CreateStyle();

    /// <summary>Creates the style of the scroll viewer.</summary>
    /// <returns>The sealed style.</returns>
    private static Style CreateStyle()
    {
        var template = new ControlTemplate(typeof(ScrollViewer)) { Factory = CreateScrollViewerTree };
        template.Seal();
        var style = new Style(typeof(ScrollViewer));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates a frozen geometry.</summary>
    /// <param name="data">The path data.</param>
    /// <returns>The geometry.</returns>
    private static Geometry CreateGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Builds the tree of the template of the scroll viewer: the content with a scroll button over each end.</summary>
    /// <param name="owner">The scroll viewer.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateScrollViewerTree(Control owner)
    {
        var grid = new Grid();
        TemplateTree.Bind(grid, Panel.BackgroundProperty, owner, Control.BackgroundProperty);
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        var presenter = new ScrollContentPresenter();
        Grid.SetColumnSpan(presenter, ColumnCount);
        TemplateTree.Bind(presenter, FrameworkElement.MarginProperty, owner, Control.PaddingProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, ContentControl.ContentProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, ContentControl.ContentTemplateProperty);
        TemplateTree.Bind(presenter, ScrollContentPresenter.CanContentScrollProperty, owner, ScrollViewer.CanContentScrollProperty);
        _ = grid.Children.Add(presenter);
        var left = CreateScrollButton(owner, ScrollBar.LineLeftCommand, HorizontalAlignment.Left, LeftEndPercent);
        _ = grid.Children.Add(left);
        var right = CreateScrollButton(owner, ScrollBar.LineRightCommand, HorizontalAlignment.Right, RightEndPercent);
        Grid.SetColumn(right, RightColumn);
        _ = grid.Children.Add(right);
        return grid;
    }

    /// <summary>Builds a button that scrolls the viewer a line, hidden at the end it scrolls to.</summary>
    /// <param name="owner">The scroll viewer.</param>
    /// <param name="command">The command that scrolls a line.</param>
    /// <param name="alignment">The end of the viewer the button is at, which decides the direction of its arrow.</param>
    /// <param name="hiddenAtPercent">The scroll position in percent at which the button is hidden.</param>
    /// <returns>The button.</returns>
    private static RepeatButton CreateScrollButton(Control owner, RoutedCommand command, HorizontalAlignment alignment, double hiddenAtPercent)
    {
        var button = new RepeatButton { Style = ButtonStyle, HorizontalContentAlignment = alignment, Command = command, CommandTarget = owner, Focusable = false };
        var visibility = new MultiBinding { Converter = VisibilityConverter, ConverterParameter = hiddenAtPercent, FallbackValue = Visibility.Collapsed };
        visibility.Bindings.Add(CreateBinding(owner, ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        visibility.Bindings.Add(CreateBinding(owner, ScrollViewer.HorizontalOffsetProperty));
        visibility.Bindings.Add(CreateBinding(owner, ScrollViewer.ExtentWidthProperty));
        visibility.Bindings.Add(CreateBinding(owner, ScrollViewer.ViewportWidthProperty));
        _ = button.SetTemplateBinding(UIElement.VisibilityProperty, visibility);
        return button;
    }

    /// <summary>Creates a one-way binding to a property of the scroll viewer.</summary>
    /// <param name="owner">The scroll viewer.</param>
    /// <param name="sourceProperty">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateBinding(Control owner, DependencyProperty sourceProperty) => new() { Source = owner, Path = new(sourceProperty), Mode = BindingMode.OneWay };

    /// <summary>Creates the style of a scroll button: it takes the colors of the ribbon.</summary>
    /// <returns>The sealed style.</returns>
    private static Style CreateButtonStyle()
    {
        var template = new ControlTemplate(typeof(RepeatButton)) { Factory = CreateButtonTree };
        AddButtonTriggers(template.Triggers);
        template.Seal();
        var style = new Style(typeof(RepeatButton));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, ButtonWidth));
        style.Setters.Add(new Setter(Control.BackgroundProperty, TemplateTree.RibbonValue(Control.BackgroundProperty)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, TemplateTree.RibbonValue(Control.BorderBrushProperty)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Builds the tree of the template of a scroll button: an arrow in two borders.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateButtonTree(Control owner)
    {
        var outerBorder = new Border { BorderThickness = new(1) };
        outerBorder.SetTemplateValue(Border.CornerRadiusProperty, LeftCorners);
        var names = TemplateTree.CreateNames(outerBorder);
        _ = TemplateTree.Named(names, OuterBorderName, outerBorder);
        TemplateTree.Bind(outerBorder, Border.BorderBrushProperty, owner, Control.BorderBrushProperty);
        TemplateTree.Bind(outerBorder, Border.BackgroundProperty, owner, Control.BackgroundProperty);
        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border());
        innerBorder.SetTemplateValue(Border.CornerRadiusProperty, LeftCorners);
        innerBorder.SetTemplateValue(Border.BackgroundProperty, InnerBackground);
        outerBorder.Child = innerBorder;
        var glyph = TemplateTree.Named(
            names,
            GlyphName,
            new ArrowPath { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        glyph.SetTemplateValue(Shape.FillProperty, GlyphFill);
        glyph.SetTemplateValue(ArrowPath.DataProperty, LeftGlyph);
        innerBorder.Child = glyph;
        return outerBorder;
    }

    /// <summary>Adds the triggers of the scroll button: the arrow at the right end, the mouse, a press and high contrast.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddButtonTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            Control.HorizontalContentAlignmentProperty,
            HorizontalAlignment.Right,
            new Setter(ArrowPath.DataProperty, RightGlyph, GlyphName),
            new Setter(Border.CornerRadiusProperty, RightCorners, OuterBorderName),
            new Setter(Border.CornerRadiusProperty, RightCorners, InnerBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), false), (TemplateTree.SelfBinding(UIElement.IsMouseOverProperty), true)],
            new Setter(Border.BackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty), InnerBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), false), (TemplateTree.SelfBinding(ButtonBase.IsPressedProperty), true)],
            new Setter(Border.BackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty), InnerBorderName)));
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), OuterBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), InnerBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), GlyphName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), true), (TemplateTree.SelfBinding(UIElement.IsMouseOverProperty), true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), InnerBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), true), (TemplateTree.SelfBinding(ButtonBase.IsPressedProperty), true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), OuterBorderName)));
    }
}
