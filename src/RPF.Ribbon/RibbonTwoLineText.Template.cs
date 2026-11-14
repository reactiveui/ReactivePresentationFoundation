// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The default style, which WPF keeps in the theme markup of the ribbon. RPF builds it in code.</content>
public partial class RibbonTwoLineText
{
    /// <summary>The name of the element around the shape.</summary>
    private const string PathGridName = "pathGrid";

    /// <summary>The space between the last line and the shape.</summary>
    private const double PathGap = 2;

    /// <summary>Creates the default style: a centered label with transparent brushes and the default template.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonTwoLineText));
        style.Setters.Add(new Setter(VerticalAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template: the first line above a row with the second line and the shape.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonTwoLineText)) { Factory = static owner => CreateTemplateTree((RibbonTwoLineText)owner) };
        var withoutPath = new Trigger { Property = PathDataProperty, Value = null };
        withoutPath.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed, PathGridName));
        template.Triggers.Add(withoutPath);
        var withoutText = new Trigger { Property = TextProperty, Value = null };
        withoutText.Setters.Add(new Setter(MarginProperty, default(Thickness), SecondLinePart));
        template.Triggers.Add(withoutText);
        return template;
    }

    /// <summary>Builds the elements of the default template for a label.</summary>
    /// <param name="owner">The label.</param>
    /// <returns>The root of the template.</returns>
    private static Grid CreateTemplateTree(RibbonTwoLineText owner)
    {
        var root = new Grid { SnapsToDevicePixels = true };
        root.RowDefinitions.Add(new());
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var names = new NameScope();
        NameScope.SetNameScope(root, names);

        var firstLine = CreateLine(owner, FirstLinePart, names);
        firstLine.TextTrimming = TextTrimming.None;
        _ = root.Children.Add(firstLine);

        var path = new Path { Name = PathPart, VerticalAlignment = VerticalAlignment.Center };
        Bind(path, Path.DataProperty, owner, PathDataProperty);
        Bind(path, Shape.FillProperty, owner, PathFillProperty);
        Bind(path, Shape.StrokeProperty, owner, PathStrokeProperty);
        names.RegisterName(PathPart, path);
        var pathGrid = new Grid { Name = PathGridName, Margin = new(PathGap, 0, 0, 0) };
        _ = BindingOperations.SetBinding(
            pathGrid,
            MinHeightProperty,
            new Binding { Source = owner, Path = new(LineHeightProperty), Mode = BindingMode.OneWay, Converter = LineHeightToMinimum.Instance });
        DockPanel.SetDock(pathGrid, Dock.Right);
        _ = pathGrid.Children.Add(path);
        names.RegisterName(PathGridName, pathGrid);

        var secondLine = CreateLine(owner, SecondLinePart, names);
        secondLine.Margin = new(0, 0, PathGap, 0);
        Bind(secondLine, TextBlock.TextTrimmingProperty, owner, TextTrimmingProperty);
        DockPanel.SetDock(secondLine, Dock.Left);

        var lastRow = new DockPanel();
        Bind(lastRow, HorizontalAlignmentProperty, owner, HorizontalAlignmentProperty);
        Grid.SetRow(lastRow, 1);
        _ = lastRow.Children.Add(pathGrid);
        _ = lastRow.Children.Add(secondLine);
        _ = root.Children.Add(lastRow);
        return root;
    }

    /// <summary>Creates a text block that shows one line with the text settings of the label.</summary>
    /// <param name="owner">The label.</param>
    /// <param name="name">The name of the template part.</param>
    /// <param name="names">The names of the template.</param>
    /// <returns>The text block.</returns>
    private static TextBlock CreateLine(RibbonTwoLineText owner, string name, NameScope names)
    {
        var line = new TextBlock { Name = name, TextWrapping = TextWrapping.NoWrap };
        Bind(line, TextBlock.BaselineOffsetProperty, owner, BaselineOffsetProperty);
        Bind(line, TextBlock.LineHeightProperty, owner, LineHeightProperty);
        Bind(line, TextBlock.LineStackingStrategyProperty, owner, LineStackingStrategyProperty);
        Bind(line, TextBlock.PaddingProperty, owner, PaddingProperty);
        Bind(line, TextBlock.TextAlignmentProperty, owner, TextAlignmentProperty);
        Bind(line, TextBlock.TextDecorationsProperty, owner, TextDecorationsProperty);
        Bind(line, TextBlock.TextEffectsProperty, owner, TextEffectsProperty);
        Bind(line, VerticalAlignmentProperty, owner, VerticalAlignmentProperty);
        names.RegisterName(name, line);
        return line;
    }

    /// <summary>Has a property of a template element follow a property of the label, as a template binding does.</summary>
    /// <param name="target">The template element.</param>
    /// <param name="targetProperty">The property of the template element.</param>
    /// <param name="owner">The label.</param>
    /// <param name="sourceProperty">The property of the label.</param>
    private static void Bind(DependencyObject target, DependencyProperty targetProperty, RibbonTwoLineText owner, DependencyProperty sourceProperty) =>
        _ = BindingOperations.SetBinding(target, targetProperty, new Binding { Source = owner, Path = new(sourceProperty), Mode = BindingMode.OneWay });

    /// <summary>Turns the line height of the label into the least height of the shape; an automatic line height asks for none.</summary>
    private sealed class LineHeightToMinimum : IValueConverter
    {
        /// <summary>Gets the converter.</summary>
        internal static LineHeightToMinimum Instance { get; } = new();

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is double height && double.IsFinite(height) && height > 0 ? height : 0.0;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => DependencyProperty.UnsetValue;
    }
}
