// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the style of the separators in the drop down.</content>
public partial class RibbonSplitButton
{
    /// <summary>The name of the border of a separator with a label.</summary>
    private const string SeparatorBorderName = "MainBorder";

    /// <summary>The name of the border that lightens a separator with a label.</summary>
    private const string SeparatorOverlayName = "Overlay";

    /// <summary>The name of the label of a separator.</summary>
    private const string SeparatorTextName = "Text";

    /// <summary>The name of the side bar of a separator without a label.</summary>
    private const string SideBarBorderName = "SideBarBorder";

    /// <summary>The name of the border that lightens the side bar of a separator without a label.</summary>
    private const string SideBarOverlayName = "SideBarOverlay";

    /// <summary>The name of the line of a separator without a label.</summary>
    private const string SeparatorLineName = "Line";

    /// <summary>
    /// Creates the style of a separator in the drop down: with a label it shows the label on the colors of the ribbon, without one it is a
    /// line beside the column of the icons.
    /// </summary>
    /// <returns>The style.</returns>
    private static Style CreateSeparatorStyle()
    {
        var style = new Style(typeof(RibbonSeparator));
        style.Setters.Add(new Setter(OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(FocusableProperty, false));
        style.Setters.Add(new Setter(BorderBrushProperty, CreateButtonRibbonBinding(Ribbon.BorderBrushProperty)));
        style.Setters.Add(new Setter(BackgroundProperty, CreateButtonRibbonBinding(Ribbon.BackgroundProperty)));
        style.Setters.Add(new Setter(FontWeightProperty, FontWeights.Bold));
        var labelTemplate = new ControlTemplate(typeof(RibbonSeparator)) { Factory = CreateSeparatorLabelTree };
        labelTemplate.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), SeparatorTextName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SeparatorOverlayName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), SeparatorBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), SeparatorBorderName)));
        style.Setters.Add(new Setter(TemplateProperty, labelTemplate));
        var lineTemplate = new ControlTemplate(typeof(RibbonSeparator)) { Factory = CreateSeparatorLineTree };
        lineTemplate.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), SideBarBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarOverlayName),
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), SeparatorLineName)));
        var withoutLabel = new Trigger { Property = RibbonSeparator.LabelProperty, Value = null };
        withoutLabel.Setters.Add(new Setter(TemplateProperty, lineTemplate));
        style.Triggers.Add(withoutLabel);
        return style;
    }

    /// <summary>Builds the tree of a separator with a label.</summary>
    /// <param name="owner">The separator.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateSeparatorLabelTree(Control owner)
    {
        var border = new Border { SnapsToDevicePixels = true, BorderThickness = new(0, 1, 0, 1) };
        var names = TemplateTree.CreateNames(border);
        _ = TemplateTree.Named(names, SeparatorBorderName, border);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        var overlay = TemplateTree.Named(names, SeparatorOverlayName, new Border());
        overlay.SetTemplateValue(Border.BackgroundProperty, SideBarHighlight);
        var text = TemplateTree.Named(names, SeparatorTextName, new TextBlock { Margin = SeparatorTextMargin });
        TemplateTree.Bind(text, TextBlock.TextProperty, owner, RibbonSeparator.LabelProperty);
        overlay.Child = text;
        border.Child = overlay;
        return border;
    }

    /// <summary>Builds the tree of a separator without a label.</summary>
    /// <param name="owner">The separator.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateSeparatorLineTree(Control owner)
    {
        var grid = new Grid { SnapsToDevicePixels = true, Margin = new(1) };
        var names = TemplateTree.CreateNames(grid);
        grid.ColumnDefinitions.Add(new() { MinWidth = IconColumnMinWidth, Width = GridLength.Auto, SharedSizeGroup = IconColumnGroup });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(ArrowColumnWidth) });
        var sideBar = TemplateTree.Named(names, SideBarBorderName, new Border { BorderThickness = new(0, 0, 1, 0), Margin = SideBarMargin });
        TemplateTree.Bind(sideBar, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(sideBar, Border.BorderBrushProperty, owner, BorderBrushProperty);
        var overlay = TemplateTree.Named(names, SideBarOverlayName, new Border());
        overlay.SetTemplateValue(Border.BackgroundProperty, SideBarHighlight);
        sideBar.Child = overlay;
        var line = TemplateTree.Named(names, SeparatorLineName, new Line { Margin = SeparatorLineMargin, X1 = 0, Y1 = 0, X2 = 1, Y2 = 0, StrokeThickness = 1, Stretch = Stretch.Fill });
        TemplateTree.Bind(line, Shape.StrokeProperty, owner, BorderBrushProperty);
        Grid.SetColumn(line, 1);
        Grid.SetColumnSpan(line, LineColumns);
        _ = grid.Children.Add(sideBar);
        _ = grid.Children.Add(line);
        return grid;
    }
}
