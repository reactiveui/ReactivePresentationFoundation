// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Reflection;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the contextual tab group, which WPF reads from its theme dictionary.</content>
public partial class RibbonContextualTabGroup
{
    /// <summary>The name of the border around the group.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border around the header.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The path of a binding to a static property.</summary>
    private const string StaticPropertyPath = "(0)";

    /// <summary>The radius of the upper corners of the borders.</summary>
    private const double CornerSize = 2;

    /// <summary>The offset of the lighter end of the gradient over the header.</summary>
    private const double GradientEnd = 1;

    /// <summary>The thickness of the borders around the header in high contrast.</summary>
    private const double HighContrastBorderSize = 2;

    /// <summary>The thickness of the lower border around the header in high contrast.</summary>
    private const double HighContrastLowerBorderSize = 3;

    /// <summary>The horizontal margin of the header.</summary>
    private const double HeaderMarginSize = 2;

    /// <summary>The y coordinate of the center and the origin of the gradient: its bottom.</summary>
    private const double GradientBottom = 1;

    /// <summary>The x coordinate of the center and the origin of the gradient: its middle.</summary>
    private const double GradientMiddle = 0.5;

    /// <summary>The light that shines on the header from below: white fading to translucent white.</summary>
    private static readonly RadialGradientBrush HeaderLight = CreateHeaderLight();

    /// <summary>The radius of the upper corners of the borders.</summary>
    private static readonly CornerRadius UpperCorners = new(CornerSize, CornerSize, 0, 0);

    /// <summary>The thickness of the border around the header.</summary>
    private static readonly Thickness InnerBorderSize = new(1, 1, 1, 2);

    /// <summary>The thickness of the border around the header in high contrast.</summary>
    private static readonly Thickness HighContrastInnerBorderSize = new(HighContrastBorderSize, HighContrastBorderSize, HighContrastBorderSize, HighContrastLowerBorderSize);

    /// <summary>The margin of the header.</summary>
    private static readonly Thickness HeaderMargin = new(HeaderMarginSize, 0, HeaderMarginSize, 0);

    /// <summary>Creates the default style: a group as high as the caption of a window, with its header centered in two rounded borders.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonContextualTabGroup));
        style.Setters.Add(new Setter(HeightProperty, CreateStaticBinding(typeof(SystemParameters).GetProperty(nameof(SystemParameters.WindowCaptionHeight)))));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(FocusableProperty, false));
        style.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Center));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template, which shows the header as text with an ellipsis when it is not a template of its own.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonContextualTabGroup)) { Factory = CreateTemplateTree };
        template.Resources.Add(new DataTemplateKey(typeof(string)), CreateTextTemplate());
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BorderThicknessProperty, HighContrastInnerBorderSize, InnerBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), InnerBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ActiveCaptionBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.ActiveCaptionTextBrushKey))));
        return template;
    }

    /// <summary>Creates the template that shows a header that is text.</summary>
    /// <returns>The template.</returns>
    private static DataTemplate CreateTextTemplate() => new()
    {
        DataType = typeof(string),
        Factory = static _ =>
        {
            var text = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
            _ = text.SetBinding(TextBlock.TextProperty, new Binding());
            return text;
        },
    };

    /// <summary>Creates the light that shines on the header from below.</summary>
    /// <returns>The frozen brush.</returns>
    private static RadialGradientBrush CreateHeaderLight()
    {
        var brush = new RadialGradientBrush
        {
            GradientOrigin = new(GradientMiddle, GradientBottom),
            Center = new(GradientMiddle, GradientBottom),
            RadiusY = GradientEnd,
        };
        brush.GradientStops.Add(new(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0x77, 0xFF, 0xFF, 0xFF), GradientEnd));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the binding to a static property.</summary>
    /// <param name="property">The static property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateStaticBinding(PropertyInfo property) => new() { Path = new(StaticPropertyPath, property), Mode = BindingMode.OneWay };

    /// <summary>Builds the tree of the default template: the header in a border in a border.</summary>
    /// <param name="owner">The group.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var outerBorder = new Border();
        var names = TemplateTree.CreateNames(outerBorder);
        _ = TemplateTree.Named(names, OuterBorderName, outerBorder);
        outerBorder.SetTemplateValue(Border.CornerRadiusProperty, UpperCorners);
        RenderOptions.SetClearTypeHint(outerBorder, ClearTypeHint.Enabled);
        TemplateTree.Bind(outerBorder, Border.PaddingProperty, owner, PaddingProperty);
        TemplateTree.Bind(outerBorder, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(outerBorder, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outerBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border());
        innerBorder.SetTemplateValue(Border.BackgroundProperty, HeaderLight);
        innerBorder.SetTemplateValue(Border.BorderThicknessProperty, InnerBorderSize);
        innerBorder.SetTemplateValue(Border.CornerRadiusProperty, UpperCorners);
        TemplateTree.Bind(innerBorder, Border.BorderBrushProperty, owner, BackgroundProperty);
        var presenter = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center, Margin = HeaderMargin };
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, HeaderProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, HeaderTemplateProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateSelectorProperty, owner, HeaderTemplateSelectorProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentStringFormatProperty, owner, HeaderStringFormatProperty);
        innerBorder.Child = presenter;
        outerBorder.Child = innerBorder;
        return outerBorder;
    }
}
