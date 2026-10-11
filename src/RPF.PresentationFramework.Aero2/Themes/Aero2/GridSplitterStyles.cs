// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>The styles of the Aero2 theme dictionary for <see cref="GridSplitter"/> and for the preview it shows while it drags.</summary>
internal static class GridSplitterStyles
{
    /// <summary>The key of the style of the preview of a splitter (U+0140).</summary>
    internal const string PreviewStyleKey = "ŀ";

    /// <summary>The color of the preview of a splitter.</summary>
    private const string PreviewColor = "#80000000";

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var preview = CreatePreviewStyle();
        dictionary.Add(PreviewStyleKey, preview);
        dictionary.Add(typeof(GridSplitter), CreateStyle(preview));
    }

    /// <summary>Creates the style of the preview: a translucent rectangle.</summary>
    /// <returns>The style.</returns>
    private static Style CreatePreviewStyle()
    {
        var rectangle = new FrameworkElementFactory(typeof(Rectangle));
        rectangle.SetValue(Shape.FillProperty, ThemeParts.CreateBrush(PreviewColor));
        var style = new Style();
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate { VisualTree = rectangle }));
        return style;
    }

    /// <summary>Creates the style of a grid splitter: a border that takes the border and background of the splitter.</summary>
    /// <param name="preview">The style of the preview.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(Style preview)
    {
        var style = new Style(typeof(GridSplitter));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style.Setters.Add(new Setter(GridSplitter.PreviewStyleProperty, preview));
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(GridSplitter)) { VisualTree = border }));
        return style;
    }
}
