// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>The style of the Aero2 theme dictionary for <see cref="GroupBox"/> and the converter of the gap its border leaves for the header.</summary>
internal static class GroupBoxStyles
{
    /// <summary>The name of the border that holds the header.</summary>
    internal const string HeaderName = "Header";

    /// <summary>The key of the border gap mask converter (BorderGapMaskConverter in the theme sources).</summary>
    internal const string GapMaskConverterKey = "Ł";

    /// <summary>The width of the line to the left of the header, which is the parameter of the converter.</summary>
    internal const string GapLineWidth = "7";

    /// <summary>The color of the border of a group box.</summary>
    private const string BorderColor = "#D5DFE5";

    /// <summary>The padding of the header.</summary>
    private const string HeaderPadding = "3,1,3,0";

    /// <summary>The width of the outer columns and the height of the last row.</summary>
    private const double EdgeSize = 6;

    /// <summary>The corner radius of the outer borders.</summary>
    private const double OuterRadius = 4;

    /// <summary>The corner radius of the border that has the color of the group box.</summary>
    private const double MiddleRadius = 3;

    /// <summary>The corner radius of the inner border.</summary>
    private const double InnerRadius = 2;

    /// <summary>The second row or column of the grid, which holds the header.</summary>
    private const int Second = 1;

    /// <summary>The third row or column of the grid, which holds the content.</summary>
    private const int Third = 2;

    /// <summary>The number of rows the borders span.</summary>
    private const int BorderRowSpan = 3;

    /// <summary>The number of columns the borders span.</summary>
    private const int BorderColumnSpan = 4;

    /// <summary>Gets the converter that creates the opacity mask of the border.</summary>
    internal static BorderGapMaskConverter GapMaskConverter { get; } = new();

    /// <summary>Gets the brush of the border of a group box.</summary>
    internal static SolidColorBrush BorderBrush { get; } = ThemeParts.CreateBrush(BorderColor);

    /// <summary>Adds the converter and the style to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(GapMaskConverterKey, GapMaskConverter);
        var style = new Style(typeof(GroupBox));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, BorderBrush));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate()));
        dictionary.Add(typeof(GroupBox), style);
    }

    /// <summary>Creates the template: the borders around the content with a gap for the header, the header and the content.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate()
    {
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        AddDefinitions(grid);
        grid.AppendChild(CreateBackground());
        grid.AppendChild(CreateOutline());
        grid.AppendChild(CreateHeader());
        grid.AppendChild(CreateContent());
        return new(typeof(GroupBox)) { VisualTree = grid };
    }

    /// <summary>Adds the columns and rows of the grid: a margin and the room of the content on each side, and the header above.</summary>
    /// <param name="grid">The factory of the grid.</param>
    private static void AddDefinitions(FrameworkElementFactory grid)
    {
        grid.AppendChild(CreateColumn(new(EdgeSize)));
        grid.AppendChild(CreateColumn(GridLength.Auto));
        grid.AppendChild(CreateColumn(new(1, GridUnitType.Star)));
        grid.AppendChild(CreateColumn(new(EdgeSize)));
        grid.AppendChild(CreateRow(GridLength.Auto));
        grid.AppendChild(CreateRow(GridLength.Auto));
        grid.AppendChild(CreateRow(new(1, GridUnitType.Star)));
        grid.AppendChild(CreateRow(new(EdgeSize)));
    }

    /// <summary>Creates a column definition.</summary>
    /// <param name="width">The width.</param>
    /// <returns>The factory of the column.</returns>
    private static FrameworkElementFactory CreateColumn(GridLength width)
    {
        var column = new FrameworkElementFactory(typeof(ColumnDefinition));
        column.SetValue(ColumnDefinition.WidthProperty, width);
        return column;
    }

    /// <summary>Creates a row definition.</summary>
    /// <param name="height">The height.</param>
    /// <returns>The factory of the row.</returns>
    private static FrameworkElementFactory CreateRow(GridLength height)
    {
        var row = new FrameworkElementFactory(typeof(RowDefinition));
        row.SetValue(RowDefinition.HeightProperty, height);
        return row;
    }

    /// <summary>
    /// Creates a border that fills the grid below the header row, with the thickness of the group box. The mask is kept off the
    /// background by drawing the background in a border of its own.
    /// </summary>
    /// <param name="brush">The border brush.</param>
    /// <param name="radius">The corner radius.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateBorder(Brush brush, double radius)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
        border.SetValue(Grid.RowProperty, Second);
        border.SetValue(Grid.RowSpanProperty, BorderRowSpan);
        border.SetValue(Grid.ColumnSpanProperty, BorderColumnSpan);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(Border.BorderBrushProperty, brush);
        return border;
    }

    /// <summary>Creates the border that draws the background of the group box.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateBackground()
    {
        var border = CreateBorder(Brushes.Transparent, OuterRadius);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        return border;
    }

    /// <summary>Creates the border whose mask leaves a gap for the header, around the two borders that draw the outline.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateOutline()
    {
        var outer = CreateBorder(Brushes.White, OuterRadius);
        outer.SetValue(UIElement.OpacityMaskProperty, CreateMask());
        var middle = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(middle, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(middle, Border.BorderBrushProperty, Control.BorderBrushProperty);
        middle.SetValue(Border.CornerRadiusProperty, new CornerRadius(MiddleRadius));
        var inner = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(inner, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        inner.SetValue(Border.BorderBrushProperty, Brushes.White);
        inner.SetValue(Border.CornerRadiusProperty, new CornerRadius(InnerRadius));
        middle.AppendChild(inner);
        outer.AppendChild(middle);
        return outer;
    }

    /// <summary>Creates the binding of the opacity mask: the converter gets the width of the header and the size of the border.</summary>
    /// <returns>The binding.</returns>
    private static MultiBinding CreateMask()
    {
        var binding = new MultiBinding { Converter = GapMaskConverter, ConverterParameter = GapLineWidth };
        binding.Bindings.Add(new Binding { ElementName = HeaderName, Path = new(FrameworkElement.ActualWidthProperty) });
        binding.Bindings.Add(new Binding { RelativeSource = RelativeSource.Self, Path = new(FrameworkElement.ActualWidthProperty) });
        binding.Bindings.Add(new Binding { RelativeSource = RelativeSource.Self, Path = new(FrameworkElement.ActualHeightProperty) });
        return binding;
    }

    /// <summary>Creates the border around the presenter of the header, which sits over the gap of the outline.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateHeader()
    {
        var border = new FrameworkElementFactory(typeof(Border), HeaderName);
        border.SetValue(Border.PaddingProperty, ThemeParts.ParseThickness(HeaderPadding));
        border.SetValue(Grid.RowProperty, 0);
        border.SetValue(Grid.RowSpanProperty, Third);
        border.SetValue(Grid.ColumnProperty, Second);
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.ContentSourceProperty, nameof(GroupBox.Header));
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        border.AppendChild(presenter);
        return border;
    }

    /// <summary>Creates the presenter of the content, which takes the padding as its margin.</summary>
    /// <returns>The factory of the presenter.</returns>
    private static FrameworkElementFactory CreateContent()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(Grid.RowProperty, Third);
        presenter.SetValue(Grid.ColumnProperty, Second);
        presenter.SetValue(Grid.ColumnSpanProperty, Third);
        ThemeParts.TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        return presenter;
    }
}
