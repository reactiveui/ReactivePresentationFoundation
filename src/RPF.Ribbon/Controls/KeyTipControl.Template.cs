// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Ribbon;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls;

#nullable disable annotations

/// <content>Builds the default style of the key tip control, which WPF reads from its theme dictionary.</content>
public partial class KeyTipControl
{
    /// <summary>The name of the border that carries the colors of the control.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border with the highlight.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The smallest width of a key tip.</summary>
    private const double SmallestWidth = 20;

    /// <summary>The space left and right of the text.</summary>
    private const double HorizontalPadding = 3;

    /// <summary>The default background of a key tip.</summary>
    private static readonly SolidColorBrush DefaultBackground = CreateBrush(0xDF, 0xE9, 0xF5);

    /// <summary>The default brush of the border of a key tip.</summary>
    private static readonly SolidColorBrush DefaultBorderBrush = CreateBrush(0xB9, 0xC9, 0xDA);

    /// <summary>The color of the text of the key tip of a disabled element.</summary>
    private static readonly SolidColorBrush DisabledForeground = CreateBrush(0x9E, 0x9E, 0x9E);

    /// <summary>Creates the default style: the colors, the status font of the system, and the template.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(KeyTipControl));
        style.Setters.Add(new Setter(BackgroundProperty, DefaultBackground));
        style.Setters.Add(new Setter(BorderBrushProperty, DefaultBorderBrush));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(PaddingProperty, new Thickness(HorizontalPadding, 0, HorizontalPadding, 0)));
        style.Setters.Add(new Setter(FontSizeProperty, new DynamicResourceExtension(SystemFonts.CaptionFontSizeKey)));
        style.Setters.Add(new Setter(FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style.Setters.Add(new Setter(FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        style.Setters.Add(new Setter(FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style.Setters.Add(new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey)));
        style.Setters.Add(new Setter(MinWidthProperty, SmallestWidth));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template with the triggers for a disabled element and for high contrast.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(KeyTipControl)) { Factory = CreateTemplateTree };
        var disabled = new Trigger { Property = IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(TextElement.ForegroundProperty, DisabledForeground, OuterBorderName));
        template.Triggers.Add(disabled);
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.InfoTextBrushKey), OuterBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.InfoBrushKey), OuterBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.InfoTextBrushKey), OuterBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName)));

        // Under high contrast the key tip of a disabled element is gray.
        var disabledInHighContrast = new MultiDataTrigger();
        disabledInHighContrast.Conditions.Add(new() { Binding = SystemParametersProxy.CreateHighContrastBinding(), Value = true });
        disabledInHighContrast.Conditions.Add(new() { Binding = new Binding { RelativeSource = new(RelativeSourceMode.Self), Path = new(IsEnabledProperty) }, Value = false });
        disabledInHighContrast.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), OuterBorderName));
        template.Triggers.Add(disabledInHighContrast);
        return template;
    }

    /// <summary>Builds the tree of the default template: the text on a highlight inside a border.</summary>
    /// <param name="owner">The key tip control.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var outerBorder = new Border { CornerRadius = new(1) };
        var names = TemplateTree.CreateNames(outerBorder);
        _ = TemplateTree.Named(names, OuterBorderName, outerBorder);
        TemplateTree.Bind(outerBorder, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(outerBorder, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outerBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);

        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border());
        innerBorder.SetTemplateValue(Border.BackgroundProperty, CreateHighlight());
        TemplateTree.Bind(innerBorder, Border.PaddingProperty, owner, PaddingProperty);
        outerBorder.Child = innerBorder;

        var text = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center };
        TemplateTree.Bind(text, TextBlock.TextProperty, owner, TextProperty);
        innerBorder.Child = text;
        return outerBorder;
    }

    /// <summary>Creates the highlight that lies over the background of the key tip.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateHighlight()
    {
        var brush = new LinearGradientBrush { StartPoint = default, EndPoint = new(0, 1) };
        brush.GradientStops.Add(new(Color.FromArgb(0xCA, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen brush of an opaque color.</summary>
    /// <param name="red">The red part.</param>
    /// <param name="green">The green part.</param>
    /// <param name="blue">The blue part.</param>
    /// <returns>The brush.</returns>
    private static SolidColorBrush CreateBrush(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();
        return brush;
    }
}
