// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the separator, which WPF reads from its theme dictionary.</content>
public partial class RibbonSeparator
{
    /// <summary>The name of the border around the label.</summary>
    private const string MainBorderName = "MainBorder";

    /// <summary>The name of the text block that shows the label.</summary>
    private const string TextName = "Text";

    /// <summary>The name of the line of a separator without a label.</summary>
    private const string LineName = "Line";

    /// <summary>The name of the highlight under the line.</summary>
    private const string HighlightLineName = "HighlightLine";

    /// <summary>Creates the default style: a separator with a label shows it on the colors of its ribbon, one without is a line with a highlight.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonSeparator));
        style.Setters.Add(new Setter(FocusableProperty, false));
        style.Setters.Add(new Setter(BackgroundProperty, TemplateTree.RibbonValue(BackgroundProperty)));
        style.Setters.Add(new Setter(BorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        var labelTemplate = new ControlTemplate(typeof(RibbonSeparator)) { Factory = CreateLabelTree };
        labelTemplate.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), TextName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), MainBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), MainBorderName)));
        style.Setters.Add(new Setter(TemplateProperty, labelTemplate));
        var lineTemplate = new ControlTemplate(typeof(RibbonSeparator)) { Factory = CreateLineTree };
        lineTemplate.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.InfoTextBrushKey), LineName),
            new Setter(Shape.StrokeProperty, Brushes.Transparent, HighlightLineName)));
        var withoutLabel = new Trigger { Property = LabelProperty, Value = null };
        withoutLabel.Setters.Add(new Setter(TemplateProperty, lineTemplate));
        style.Triggers.Add(withoutLabel);
        return style;
    }

    /// <summary>Builds the tree of a separator with a label.</summary>
    /// <param name="owner">The separator.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateLabelTree(Control owner)
    {
        var border = new Border();
        var names = TemplateTree.CreateNames(border);
        _ = TemplateTree.Named(names, MainBorderName, border);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(border, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        var text = TemplateTree.Named(names, TextName, new TextBlock());
        TemplateTree.Bind(text, TextBlock.TextProperty, owner, LabelProperty);
        border.Child = text;
        return border;
    }

    /// <summary>Builds the tree of a separator without a label.</summary>
    /// <param name="owner">The separator.</param>
    /// <returns>The root of the tree.</returns>
    private static StackPanel CreateLineTree(Control owner)
    {
        var panel = new StackPanel();
        var names = TemplateTree.CreateNames(panel);
        var line = TemplateTree.Named(names, LineName, CreateLine());
        TemplateTree.Bind(line, Shape.StrokeProperty, owner, BorderBrushProperty);
        var highlight = TemplateTree.Named(names, HighlightLineName, CreateLine());
        highlight.SetTemplateValue(Shape.StrokeProperty, Brushes.White);
        _ = panel.Children.Add(line);
        _ = panel.Children.Add(highlight);
        return panel;
    }

    /// <summary>Creates a horizontal line that fills the width it is given.</summary>
    /// <returns>The line.</returns>
    private static Line CreateLine() => new() { X1 = 0, Y1 = 0, X2 = 1, Y2 = 0, StrokeThickness = 1, Stretch = Stretch.Fill };
}
